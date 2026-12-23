using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using FleMot.Api.Features.Search;
using FleMot.Api.Features.Words;
using FleMot.Api.Infrastructure.Db;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FleMot.Api.Tests;

public class WordsTests(FleMotApiFactory factory) : IClassFixture<FleMotApiFactory>, IAsyncLifetime
{
    public Task InitializeAsync() => factory.ResetDatabaseAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task SaveWord_ExistingEntry_SavesAndReturnsTheWord()
    {
        // Arrange
        HttpClient client = await CreateRegisteredClientAsync();
        Guid wordEntryId = await AddWordEntryAsync("maison");

        // Act
        HttpResponseMessage response = await SaveWordAsync(client, wordEntryId);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        // Raw JSON, not SavedWordResponse: this checks the field names of the contract in docs/api-v1.md.
        using JsonDocument json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        JsonElement root = json.RootElement;
        Guid savedWordId = root.GetProperty("id").GetGuid();
        Assert.Equal($"/api/v1/words/{savedWordId}", response.Headers.Location?.OriginalString);
        Assert.Equal("maison", root.GetProperty("word").GetString());
        Assert.Equal("fr", root.GetProperty("learningLanguage").GetString());
        Assert.Equal("en", root.GetProperty("translationLanguage").GetString());
        Assert.Equal(DateTimeKind.Utc, root.GetProperty("savedAt").GetDateTime().Kind);

        // The entry has 4 examples, and the standard plan sees 2.
        JsonElement examples = root.GetProperty("examples");
        Assert.Equal(2, examples.GetArrayLength());
        Assert.Equal("Text 1", examples[0].GetProperty("text").GetString());

        SavedWord savedWord = Assert.Single(await ReadSavedWordsAsync());
        Assert.Equal(savedWordId, savedWord.Id);
        Assert.Equal(wordEntryId, savedWord.WordEntryId);
    }

    [Fact]
    public async Task SaveWord_MissingWordEntryId_ReturnsBadRequest()
    {
        // Arrange
        HttpClient client = await CreateRegisteredClientAsync();

        // Act
        HttpResponseMessage response = await client.PostAsJsonAsync("/api/v1/words", new { });

        // Assert
        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "validation_failed");
    }

    [Fact]
    public async Task SaveWord_UserNotRegistered_ReturnsForbidden()
    {
        // Arrange
        Guid wordEntryId = await AddWordEntryAsync("maison");

        // Act
        HttpResponseMessage response = await SaveWordAsync(factory.CreateSignedInClient(), wordEntryId);

        // Assert
        await AssertProblemAsync(response, HttpStatusCode.Forbidden, "user_not_registered");
    }

    [Fact]
    public async Task SaveWord_UnknownEntry_ReturnsNotFound()
    {
        // Arrange
        HttpClient client = await CreateRegisteredClientAsync();

        // Act
        HttpResponseMessage response = await SaveWordAsync(client, Guid.CreateVersion7());

        // Assert
        await AssertProblemAsync(response, HttpStatusCode.NotFound, "word_entry_not_found");
    }

    [Fact]
    public async Task SaveWord_SameWordTwice_ReturnsConflictAndKeepsOneRow()
    {
        // Arrange
        HttpClient client = await CreateRegisteredClientAsync();
        Guid wordEntryId = await AddWordEntryAsync("maison");
        (await SaveWordAsync(client, wordEntryId)).EnsureSuccessStatusCode();

        // Act
        HttpResponseMessage response = await SaveWordAsync(client, wordEntryId);

        // Assert
        await AssertProblemAsync(response, HttpStatusCode.Conflict, "duplicate_word");
        Assert.Single(await ReadSavedWordsAsync());
    }

    [Fact]
    public async Task ListWords_SeveralWords_ReturnsNewestFirst()
    {
        // Arrange
        HttpClient client = await CreateRegisteredClientAsync();
        await SaveNewWordsAsync(client, "maison", "livre");

        // Act
        using JsonDocument json = await ReadListAsync(client, "");

        // Assert
        JsonElement root = json.RootElement;
        Assert.Equal(["livre", "maison"], ReadWords(root));
        Assert.Equal(1, root.GetProperty("page").GetInt32());
        Assert.Equal(20, root.GetProperty("pageSize").GetInt32());
        Assert.Equal(2, root.GetProperty("totalCount").GetInt32());

        // Same shape as the answer of POST /words, with the examples cut to the standard plan.
        JsonElement newest = root.GetProperty("items")[0];
        Assert.NotEqual(Guid.Empty, newest.GetProperty("id").GetGuid());
        Assert.Equal(2, newest.GetProperty("examples").GetArrayLength());
    }

    [Theory]
    [InlineData(1, new[] { "arbre", "livre" })]
    [InlineData(2, new[] { "maison" })]
    [InlineData(3, new string[0])]
    public async Task ListWords_EachPage_ReturnsItsOwnWords(int page, string[] expectedWords)
    {
        // Arrange
        HttpClient client = await CreateRegisteredClientAsync();
        await SaveNewWordsAsync(client, "maison", "livre", "arbre");

        // Act
        using JsonDocument json = await ReadListAsync(client, $"?page={page}&pageSize=2");

        // Assert
        Assert.Equal(expectedWords, ReadWords(json.RootElement));
        Assert.Equal(3, json.RootElement.GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task ListWords_TwoUsers_ReturnsOnlyTheUsersOwnWords()
    {
        // Arrange
        HttpClient client = await CreateRegisteredClientAsync();
        HttpClient otherClient = await CreateRegisteredClientAsync("other-user");
        await SaveNewWordsAsync(client, "maison");
        await SaveNewWordsAsync(otherClient, "livre", "arbre");

        // Act
        using JsonDocument json = await ReadListAsync(client, "");

        // Assert
        Assert.Equal(["maison"], ReadWords(json.RootElement));
        Assert.Equal(1, json.RootElement.GetProperty("totalCount").GetInt32());
    }

    [Theory]
    [InlineData("?page=0")]
    [InlineData("?page=2000000000")]
    [InlineData("?pageSize=0")]
    [InlineData("?pageSize=101")]
    public async Task ListWords_BadPaging_ReturnsBadRequest(string query)
    {
        // Arrange
        HttpClient client = await CreateRegisteredClientAsync();

        // Act
        HttpResponseMessage response = await client.GetAsync("/api/v1/words" + query);

        // Assert
        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "validation_failed");
    }

    [Fact]
    public async Task ListWords_UserNotRegistered_ReturnsForbidden()
    {
        // Act
        HttpResponseMessage response = await factory.CreateSignedInClient().GetAsync("/api/v1/words");

        // Assert
        await AssertProblemAsync(response, HttpStatusCode.Forbidden, "user_not_registered");
    }

    [Fact]
    public async Task DeleteWord_OwnWord_RemovesItAndKeepsTheEntry()
    {
        // Arrange
        HttpClient client = await CreateRegisteredClientAsync();
        await SaveNewWordsAsync(client, "maison", "livre");
        SavedWord wordToDelete = (await ReadSavedWordsAsync()).OrderBy(savedWord => savedWord.SavedAt).First();

        // Act
        HttpResponseMessage response = await client.DeleteAsync($"/api/v1/words/{wordToDelete.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        using JsonDocument json = await ReadListAsync(client, "");
        Assert.Equal(["livre"], ReadWords(json.RootElement));

        // Saving the same entry again works only if the shared entry is still there.
        HttpResponseMessage saveAgain = await SaveWordAsync(client, wordToDelete.WordEntryId);
        Assert.Equal(HttpStatusCode.Created, saveAgain.StatusCode);
    }

    [Fact]
    public async Task DeleteWord_WordOfAnotherUser_ReturnsNotFoundAndKeepsIt()
    {
        // Arrange
        HttpClient client = await CreateRegisteredClientAsync();
        HttpClient otherClient = await CreateRegisteredClientAsync("other-user");
        await SaveNewWordsAsync(otherClient, "maison");
        Guid otherWordId = Assert.Single(await ReadSavedWordsAsync()).Id;

        // Act
        HttpResponseMessage response = await client.DeleteAsync($"/api/v1/words/{otherWordId}");

        // Assert
        await AssertProblemAsync(response, HttpStatusCode.NotFound, "saved_word_not_found");
        Assert.Single(await ReadSavedWordsAsync());
    }

    [Fact]
    public async Task DeleteWord_UnknownId_ReturnsNotFound()
    {
        // Arrange
        HttpClient client = await CreateRegisteredClientAsync();

        // Act
        HttpResponseMessage response = await client.DeleteAsync($"/api/v1/words/{Guid.CreateVersion7()}");

        // Assert
        await AssertProblemAsync(response, HttpStatusCode.NotFound, "saved_word_not_found");
    }

    [Fact]
    public async Task DeleteWord_IdIsNotAGuid_ReturnsBadRequest()
    {
        // Arrange
        HttpClient client = await CreateRegisteredClientAsync();

        // Act
        HttpResponseMessage response = await client.DeleteAsync("/api/v1/words/abc");

        // Assert
        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "validation_failed");
    }

    [Fact]
    public async Task DeleteWord_UserNotRegistered_ReturnsForbidden()
    {
        // Act
        HttpResponseMessage response = await factory.CreateSignedInClient()
            .DeleteAsync($"/api/v1/words/{Guid.CreateVersion7()}");

        // Assert
        await AssertProblemAsync(response, HttpStatusCode.Forbidden, "user_not_registered");
    }

    // Saved one after the other, so the last word is the newest.
    private async Task SaveNewWordsAsync(HttpClient client, params string[] words)
    {
        foreach (string word in words)
        {
            Guid wordEntryId = await AddWordEntryAsync(word);
            (await SaveWordAsync(client, wordEntryId)).EnsureSuccessStatusCode();
        }
    }

    private static async Task<JsonDocument> ReadListAsync(HttpClient client, string query)
    {
        HttpResponseMessage response = await client.GetAsync("/api/v1/words" + query);
        response.EnsureSuccessStatusCode();
        return JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    }

    private static string[] ReadWords(JsonElement root) =>
        root.GetProperty("items").EnumerateArray()
            .Select(item => item.GetProperty("word").GetString()!)
            .ToArray();

    private static Task<HttpResponseMessage> SaveWordAsync(HttpClient client, Guid wordEntryId) =>
        client.PostAsJsonAsync("/api/v1/words", new { wordEntryId });

    private static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        using JsonDocument json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(code, json.RootElement.GetProperty("code").GetString());
    }

    private async Task<HttpClient> CreateRegisteredClientAsync(string uid = "test-auth-id")
    {
        HttpClient client = factory.CreateSignedInClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.UidHeader, uid);
        // GET /me creates the user. Saving a word never does.
        (await client.GetAsync("/api/v1/me")).EnsureSuccessStatusCode();
        return client;
    }

    // Straight into the database: these tests are about saving, not about searching.
    private async Task<Guid> AddWordEntryAsync(string word)
    {
        List<GeneratedExample> examples = Enumerable.Range(1, 4)
            .Select(number => new GeneratedExample($"Text {number}", $"Translation {number}", $"Sense {number}"))
            .ToList();
        WordEntry entry = new WordEntry(word, "fr", "en", examples, "fake-model", 1);

        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        AppDbContext dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        dbContext.WordEntries.Add(entry);
        await dbContext.SaveChangesAsync();
        return entry.Id;
    }

    private async Task<List<SavedWord>> ReadSavedWordsAsync()
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        AppDbContext dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await dbContext.SavedWords.ToListAsync();
    }
}
