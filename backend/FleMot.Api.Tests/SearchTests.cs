using System.Net;
using System.Text.Json;

using FleMot.Api.Features.Search;
using FleMot.Api.Infrastructure.Db;
using FleMot.Api.Shared.Errors;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FleMot.Api.Tests;

public class SearchApiFactory : MoreLanguagesApiFactory
{
    public const int SearchesPerMinute = 5;

    public FakeExampleGenerator Generator { get; } = new FakeExampleGenerator();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        // Low, so a test reaches the daily limit in a few searches. No other search test uses more than 2 words.
        builder.UseSetting("PlanLimits:Standard:SearchesPerDay", "3");
        // Low for the same reason. Each client has its own host and counter, and no other test searches more than 4 times.
        builder.UseSetting("SearchRateLimit:SearchesPerMinute", SearchesPerMinute.ToString());
        builder.ConfigureTestServices(services => services.AddSingleton<IExampleGenerator>(Generator));
    }
}

public class SearchTests(SearchApiFactory factory) : IClassFixture<SearchApiFactory>, IAsyncLifetime
{
    public Task InitializeAsync()
    {
        factory.Generator.Reset();
        return factory.ResetDatabaseAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Search_Miss_GeneratesAndSavesTheEntry()
    {
        // Arrange
        HttpClient client = await CreateRegisteredClientAsync();

        // Act
        HttpResponseMessage response = await SearchAsync(client, "maison");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using JsonDocument json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        JsonElement root = json.RootElement;
        Assert.Equal("maison", root.GetProperty("word").GetString());
        Assert.Equal(JsonValueKind.Null, root.GetProperty("correctedFrom").ValueKind);
        Assert.Equal("fr", root.GetProperty("learningLanguage").GetString());
        Assert.Equal("en", root.GetProperty("translationLanguage").GetString());

        // The standard plan sees 2 examples, but all 4 are saved.
        JsonElement examples = root.GetProperty("examples");
        Assert.Equal(2, examples.GetArrayLength());
        Assert.Equal("Text 1", examples[0].GetProperty("text").GetString());
        Assert.Equal("fr", examples[0].GetProperty("textLanguage").GetString());
        Assert.Equal("Translation 1", examples[0].GetProperty("translation").GetString());
        Assert.Equal("en", examples[0].GetProperty("translationLanguage").GetString());
        Assert.Equal("Sense 1", examples[0].GetProperty("sense").GetString());

        WordEntry entry = Assert.Single(await ReadEntriesAsync());
        Assert.Equal(entry.Id, root.GetProperty("wordEntryId").GetGuid());
        Assert.Equal(4, entry.Examples.Count);
        Assert.Equal("fake-model", entry.Model);
        Assert.Equal(7, entry.PromptVersion);
    }

    [Fact]
    public async Task Search_Hit_ReturnsTheSameEntryWithoutGenerating()
    {
        // Arrange
        HttpClient client = await CreateRegisteredClientAsync();
        Guid firstId = await SearchIdAsync(client, "maison");

        // Act
        Guid secondId = await SearchIdAsync(client, " MAISON ");

        // Assert
        Assert.Equal(firstId, secondId);
        Assert.Equal(1, factory.Generator.CallCount);
    }

    [Fact]
    public async Task Search_SpellingMistake_SavesTheCorrectedWord()
    {
        // Arrange
        HttpClient client = await CreateRegisteredClientAsync();
        factory.Generator.Answer = () => Task.FromResult(FakeExampleGenerator.Correction("École"));

        // Act
        HttpResponseMessage response = await SearchAsync(client, "Ecole");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using JsonDocument json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("école", json.RootElement.GetProperty("word").GetString());
        Assert.Equal("Ecole", json.RootElement.GetProperty("correctedFrom").GetString());
        Assert.Equal("école", Assert.Single(await ReadEntriesAsync()).Word);
    }

    [Fact]
    public async Task Search_CorrectedWordAlreadyCached_ReturnsTheCachedEntry()
    {
        // Arrange
        HttpClient client = await CreateRegisteredClientAsync();
        Guid cachedId = await SearchIdAsync(client, "école");
        factory.Generator.Answer = () => Task.FromResult(FakeExampleGenerator.Correction("école"));

        // Act
        Guid correctedId = await SearchIdAsync(client, "ecole");

        // Assert
        Assert.Equal(cachedId, correctedId);
        Assert.Single(await ReadEntriesAsync());
    }

    [Fact]
    public async Task Search_SameMistakeTwice_UsesTheRememberedCorrection()
    {
        // Arrange
        HttpClient client = await CreateRegisteredClientAsync();
        factory.Generator.Answer = () => Task.FromResult(FakeExampleGenerator.Correction("école"));
        Guid firstId = await SearchIdAsync(client, "ecole");

        // Act
        HttpResponseMessage response = await SearchAsync(client, "ecole");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using JsonDocument json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(firstId, json.RootElement.GetProperty("wordEntryId").GetGuid());
        Assert.Equal("ecole", json.RootElement.GetProperty("correctedFrom").GetString());
        Assert.Equal(1, factory.Generator.CallCount);
    }

    [Fact]
    public async Task Search_SameInvalidWordTwice_AsksTheGeneratorOnce()
    {
        // Arrange
        HttpClient client = await CreateRegisteredClientAsync();
        factory.Generator.Answer = () => Task.FromResult(FakeExampleGenerator.NotAWord());
        await SearchAsync(client, "xqzt");

        // Act
        HttpResponseMessage response = await SearchAsync(client, "xqzt");

        // Assert
        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "invalid_word");
        Assert.Equal(1, factory.Generator.CallCount);
    }

    [Fact]
    public async Task Search_ConcurrentFirstSearches_ReturnTheSameEntry()
    {
        // Arrange
        HttpClient client = await CreateRegisteredClientAsync();

        // No answer until both requests ask for one, so both have missed the cache for sure.
        TaskCompletionSource bothMissed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        factory.Generator.Answer = async () =>
        {
            if (factory.Generator.CallCount == 2)
            {
                bothMissed.TrySetResult();
            }

            await bothMissed.Task.WaitAsync(TimeSpan.FromSeconds(10));
            return FakeExampleGenerator.ValidWord();
        };

        // Act
        Guid[] ids = await Task.WhenAll(SearchIdAsync(client, "maison"), SearchIdAsync(client, "maison"));

        // Assert
        Assert.Equal(ids[0], ids[1]);
        Assert.Single(await ReadEntriesAsync());
    }

    [Fact]
    public async Task Search_MissingWord_ReturnsValidationFailed()
    {
        // Arrange
        HttpClient client = await CreateRegisteredClientAsync();

        // Act
        HttpResponseMessage response = await client.GetAsync("/api/v1/search");

        // Assert
        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "validation_failed");
    }

    [Theory]
    [InlineData("de", "en", "unsupported_language")]
    [InlineData("en", "en", "same_language")]
    public async Task Search_BadLanguages_ReturnsBadRequest(string lang, string to, string code)
    {
        // Arrange
        HttpClient client = await CreateRegisteredClientAsync();

        // Act
        HttpResponseMessage response = await client.GetAsync($"/api/v1/search?word=maison&lang={lang}&to={to}");

        // Assert
        await AssertProblemAsync(response, HttpStatusCode.BadRequest, code);
    }

    [Fact]
    public async Task Search_TextRefusedByPreFilter_ReturnsInvalidWordWithoutGenerating()
    {
        // Arrange
        HttpClient client = await CreateRegisteredClientAsync();

        // Act
        HttpResponseMessage response = await SearchAsync(client, "m@ison");

        // Assert
        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "invalid_word");
        Assert.Equal(0, factory.Generator.CallCount);
    }

    [Fact]
    public async Task Search_NotAWord_ReturnsInvalidWordAndSavesNothing()
    {
        // Arrange
        HttpClient client = await CreateRegisteredClientAsync();
        factory.Generator.Answer = () => Task.FromResult(FakeExampleGenerator.NotAWord());

        // Act
        HttpResponseMessage response = await SearchAsync(client, "xqzt");

        // Assert
        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "invalid_word");
        Assert.Empty(await ReadEntriesAsync());
    }

    [Fact]
    public async Task Search_CorrectionRefusedByPreFilter_ReturnsInvalidWordAndSavesNothing()
    {
        // Arrange
        HttpClient client = await CreateRegisteredClientAsync();
        factory.Generator.Answer = () => Task.FromResult(FakeExampleGenerator.Correction("<b>maison</b>"));

        // Act
        HttpResponseMessage response = await SearchAsync(client, "maisn");

        // Assert
        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "invalid_word");
        Assert.Empty(await ReadEntriesAsync());
    }

    [Fact]
    public async Task Search_NoToken_ReturnsUnauthorized()
    {
        // Act
        HttpResponseMessage response = await SearchAsync(factory.CreateClient(), "maison");

        // Assert
        await AssertProblemAsync(response, HttpStatusCode.Unauthorized, "unauthorized");
    }

    [Fact]
    public async Task Search_UserNotRegistered_ReturnsForbidden()
    {
        // Act
        HttpResponseMessage response = await SearchAsync(factory.CreateSignedInClient(), "maison");

        // Assert
        await AssertProblemAsync(response, HttpStatusCode.Forbidden, "user_not_registered");
    }

    [Fact]
    public async Task Search_GeneratorDown_ReturnsServiceUnavailableAndSavesNothing()
    {
        // Arrange
        HttpClient client = await CreateRegisteredClientAsync();
        factory.Generator.Answer = () => throw new ServiceUnavailableException();

        // Act
        HttpResponseMessage response = await SearchAsync(client, "maison");

        // Assert
        await AssertProblemAsync(response, HttpStatusCode.ServiceUnavailable, "service_unavailable");
        Assert.Empty(await ReadEntriesAsync());
    }

    [Fact]
    public async Task Search_CountsEachDistinctWordOncePerDay()
    {
        // Arrange
        HttpClient client = await CreateRegisteredClientAsync();

        // Act
        await SearchIdAsync(client, "maison");
        await SearchIdAsync(client, "maison");
        factory.Generator.Answer = () => Task.FromResult(FakeExampleGenerator.Correction("école"));
        await SearchIdAsync(client, "ecole");
        await SearchIdAsync(client, "école");

        // Assert: "ecole" and "école" are the same word.
        Assert.Equal(2, await ReadSearchesTodayAsync(client));
    }

    [Fact]
    public async Task Search_InvalidWord_CountsOnlyWhenTheGeneratorChecksIt()
    {
        // Arrange
        HttpClient client = await CreateRegisteredClientAsync();
        factory.Generator.Answer = () => Task.FromResult(FakeExampleGenerator.NotAWord());

        // Act
        await SearchAsync(client, "m@ison");
        await SearchAsync(client, "xqzt");
        await SearchAsync(client, "xqzt");

        // Assert
        Assert.Equal(1, await ReadSearchesTodayAsync(client));
    }

    [Fact]
    public async Task Search_GeneratorDown_DoesNotCount()
    {
        // Arrange
        HttpClient client = await CreateRegisteredClientAsync();
        factory.Generator.Answer = () => throw new ServiceUnavailableException();

        // Act
        await SearchAsync(client, "maison");

        // Assert
        Assert.Equal(0, await ReadSearchesTodayAsync(client));
    }

    [Fact]
    public async Task Search_NewMistakeOfCountedWord_CountsOnce()
    {
        // Arrange
        HttpClient client = await CreateRegisteredClientAsync();
        await SearchIdAsync(client, "école");
        factory.Generator.Answer = () => Task.FromResult(FakeExampleGenerator.Correction("école"));

        // Act
        await SearchIdAsync(client, "ecole");
        await SearchIdAsync(client, "ecole");

        // Assert: one for "école", one for the paid call of "ecole", none for the remembered mistake.
        Assert.Equal(2, await ReadSearchesTodayAsync(client));
    }

    [Fact]
    public async Task Search_CancelledDuringGeneration_IsSavedAndCounted()
    {
        // Arrange: the generator answers only after the client has left.
        HttpClient client = await CreateRegisteredClientAsync();
        TaskCompletionSource generatorCalled = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        TaskCompletionSource clientLeft = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        factory.Generator.Answer = async () =>
        {
            generatorCalled.TrySetResult();
            await clientLeft.Task.WaitAsync(TimeSpan.FromSeconds(10));
            return FakeExampleGenerator.ValidWord();
        };
        using CancellationTokenSource cancellation = new CancellationTokenSource();
        Task<HttpResponseMessage> search = client.GetAsync("/api/v1/search?word=maison", cancellation.Token);
        await generatorCalled.Task.WaitAsync(TimeSpan.FromSeconds(10));

        // Act
        await cancellation.CancelAsync();
        clientLeft.SetResult();
        // The test server ends this task only when the server has finished.
        // WhenAny, because it does not throw: the client has left, so its result does not matter.
        await Task.WhenAny(search);

        // Assert: the second search is a cache hit, so cancelling again and again costs nothing more.
        Assert.Equal(1, await ReadSearchesTodayAsync(client));
        await SearchIdAsync(client, "maison");
        Assert.Equal(1, factory.Generator.CallCount);
        Assert.Equal(1, await ReadSearchesTodayAsync(client));
    }

    [Fact]
    public async Task Search_NewWordOverDailyLimit_ReturnsTooManyRequestsWithoutGenerating()
    {
        // Arrange
        HttpClient client = await CreateRegisteredClientAsync();
        await SearchIdAsync(client, "maison");
        await SearchIdAsync(client, "pain");
        await SearchIdAsync(client, "livre");

        // Act
        HttpResponseMessage response = await SearchAsync(client, "chien");

        // Assert
        await AssertProblemAsync(response, HttpStatusCode.TooManyRequests, "daily_search_limit_reached");
        TimeSpan? retryAfter = response.Headers.RetryAfter?.Delta;
        Assert.NotNull(retryAfter);
        Assert.InRange(retryAfter.Value, TimeSpan.FromSeconds(1), TimeSpan.FromDays(1));
        Assert.Equal(3, factory.Generator.CallCount);
    }

    [Fact]
    public async Task Search_WordAlreadyCountedAtDailyLimit_StillWorks()
    {
        // Arrange
        HttpClient client = await CreateRegisteredClientAsync();
        await SearchIdAsync(client, "maison");
        await SearchIdAsync(client, "pain");
        await SearchIdAsync(client, "livre");

        // Act
        HttpResponseMessage response = await SearchAsync(client, "pain");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Search_KnownMistakeOfCountedWordAtDailyLimit_StillWorks()
    {
        // Arrange
        HttpClient client = await CreateRegisteredClientAsync();
        factory.Generator.Answer = () => Task.FromResult(FakeExampleGenerator.Correction("école"));
        await SearchIdAsync(client, "ecole");
        factory.Generator.Answer = () => Task.FromResult(FakeExampleGenerator.ValidWord());
        await SearchIdAsync(client, "pain");
        await SearchIdAsync(client, "livre");

        // Act
        HttpResponseMessage response = await SearchAsync(client, "ecole");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Search_TooManyInAMinute_ReturnsRateLimited()
    {
        // Arrange
        HttpClient client = await CreateRegisteredClientAsync();
        await UseAllSearchesOfTheMinuteAsync(client);

        // Act
        HttpResponseMessage response = await SearchAsync(client, "maison");

        // Assert
        await AssertProblemAsync(response, HttpStatusCode.TooManyRequests, "rate_limited");
        TimeSpan? retryAfter = response.Headers.RetryAfter?.Delta;
        Assert.NotNull(retryAfter);
        Assert.InRange(retryAfter.Value, TimeSpan.FromSeconds(1), TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task Search_AnotherUserIsRateLimited_StillWorks()
    {
        // Arrange
        HttpClient client = await CreateRegisteredClientAsync();
        await UseAllSearchesOfTheMinuteAsync(client);
        HttpResponseMessage blockedResponse = await SearchAsync(client, "maison");
        Assert.Equal(HttpStatusCode.TooManyRequests, blockedResponse.StatusCode);

        // The same client: a second one would have its own host, so its own counters.
        client.DefaultRequestHeaders.Add(TestAuthHandler.UidHeader, "another-user");
        (await client.GetAsync("/api/v1/me")).EnsureSuccessStatusCode();

        // Act
        HttpResponseMessage response = await SearchAsync(client, "maison");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    // The same word each time: different words would reach the daily limit first.
    private static async Task UseAllSearchesOfTheMinuteAsync(HttpClient client)
    {
        for (int i = 0; i < SearchApiFactory.SearchesPerMinute; i++)
        {
            await SearchIdAsync(client, "maison");
        }
    }

    private async Task<HttpClient> CreateRegisteredClientAsync()
    {
        HttpClient client = factory.CreateSignedInClient();
        HttpResponseMessage response = await client.GetAsync("/api/v1/me");
        response.EnsureSuccessStatusCode();
        return client;
    }

    private static Task<HttpResponseMessage> SearchAsync(HttpClient client, string word) =>
        client.GetAsync($"/api/v1/search?word={Uri.EscapeDataString(word)}");

    private static async Task<Guid> SearchIdAsync(HttpClient client, string word)
    {
        HttpResponseMessage response = await SearchAsync(client, word);
        response.EnsureSuccessStatusCode();
        using JsonDocument json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("wordEntryId").GetGuid();
    }

    private static async Task<int> ReadSearchesTodayAsync(HttpClient client)
    {
        using JsonDocument json = JsonDocument.Parse(await client.GetStringAsync("/api/v1/me"));
        return json.RootElement.GetProperty("usage").GetProperty("searchesToday").GetInt32();
    }

    private static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        using JsonDocument json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(code, json.RootElement.GetProperty("code").GetString());
    }

    private async Task<List<WordEntry>> ReadEntriesAsync()
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        AppDbContext dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await dbContext.WordEntries.AsNoTracking().ToListAsync();
    }
}
