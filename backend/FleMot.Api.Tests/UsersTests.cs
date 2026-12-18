using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using FleMot.Api.Infrastructure.Db;

using Microsoft.AspNetCore.Hosting;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;

namespace FleMot.Api.Tests;

// The real config has one language per list, so no language change and no same-language request would be possible.
public class MoreLanguagesApiFactory : FleMotApiFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("Languages:SupportedLearningLanguages:1", "en");
        builder.UseSetting("Languages:SupportedTranslationLanguages:1", "ar");
    }
}

public class UsersTests(MoreLanguagesApiFactory factory) : IClassFixture<MoreLanguagesApiFactory>, IAsyncLifetime
{
    // xUnit creates a new instance of this class for each test, so every test starts from an empty table.
    public Task InitializeAsync() => factory.ResetDatabaseAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task GetMe_FirstCall_CreatesUserWithDefaults()
    {
        // Arrange
        HttpClient client = factory.CreateSignedInClient();

        // Act
        HttpResponseMessage response = await client.GetAsync("/api/v1/me");
        string body = await response.Content.ReadAsStringAsync();

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        // Raw JSON, not MeResponse: this checks the field names of the contract in docs/api-v1.md.
        using JsonDocument json = JsonDocument.Parse(body);
        JsonElement root = json.RootElement;
        Assert.Equal("standard", root.GetProperty("plan").GetString());
        Assert.Equal("fr", root.GetProperty("learningLanguage").GetString());
        Assert.Equal("en", root.GetProperty("translationLanguage").GetString());
        Assert.Equal(10, root.GetProperty("limits").GetProperty("maxSavedWords").GetInt32());
        Assert.Equal(0, root.GetProperty("usage").GetProperty("savedWords").GetInt32());

        Assert.Equal(1, await CountUsersAsync());
    }

    [Fact]
    public async Task GetMe_SecondCall_ReturnsSameUser()
    {
        // Arrange
        HttpClient client = factory.CreateSignedInClient();

        // Act
        string firstId = await GetMeIdAsync(client);
        string secondId = await GetMeIdAsync(client);

        // Assert
        Assert.Equal(firstId, secondId);
        Assert.Equal(1, await CountUsersAsync());
    }

    [Fact]
    public async Task GetMe_ConcurrentFirstCalls_ReturnSameUser()
    {
        // Arrange
        HttpClient client = factory.CreateSignedInClient();
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        AppDbContext dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // Without the lock the calls rarely overlap, and the test would pass without the fix.
        // SHARE mode lets both calls read "no user" but makes both inserts wait.
        await using IDbContextTransaction transaction = await dbContext.Database.BeginTransactionAsync();
        await dbContext.Database.ExecuteSqlRawAsync("LOCK TABLE users IN SHARE MODE");

        // Act
        Task<string> first = GetMeIdAsync(client);
        Task<string> second = GetMeIdAsync(client);
        await WaitForBlockedInsertsAsync(dbContext, 2);
        await transaction.CommitAsync();
        string[] ids = await Task.WhenAll(first, second);

        // Assert
        Assert.Equal(ids[0], ids[1]);
        Assert.Equal(1, await CountUsersAsync());
    }

    [Fact]
    public async Task PutLanguages_ValidLanguages_ReturnsUpdatedUser()
    {
        // Arrange
        HttpClient client = factory.CreateSignedInClient();
        string id = await GetMeIdAsync(client);

        // Act
        HttpResponseMessage response = await PutLanguagesAsync(client, "fr", "ar");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using JsonDocument putJson = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(id, putJson.RootElement.GetProperty("id").GetString());
        Assert.Equal("fr", putJson.RootElement.GetProperty("learningLanguage").GetString());
        Assert.Equal("ar", putJson.RootElement.GetProperty("translationLanguage").GetString());

        // A second request reads the database, so a missing save cannot pass.
        using JsonDocument getJson = JsonDocument.Parse(await client.GetStringAsync("/api/v1/me"));
        Assert.Equal("ar", getJson.RootElement.GetProperty("translationLanguage").GetString());
    }

    [Fact]
    public async Task PutLanguages_UnsupportedLanguage_ReturnsBadRequest()
    {
        // Arrange
        HttpClient client = factory.CreateSignedInClient();
        await GetMeIdAsync(client);

        // Act
        HttpResponseMessage response = await PutLanguagesAsync(client, "de", "en");

        // Assert
        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "unsupported_language");
    }

    [Fact]
    public async Task PutLanguages_SameLanguage_ReturnsBadRequest()
    {
        // Arrange
        HttpClient client = factory.CreateSignedInClient();
        await GetMeIdAsync(client);

        // Act
        HttpResponseMessage response = await PutLanguagesAsync(client, "en", "en");

        // Assert
        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "same_language");
    }

    [Fact]
    public async Task PutLanguages_UserNotRegistered_ReturnsForbidden()
    {
        // Arrange
        HttpClient client = factory.CreateSignedInClient();

        // Act
        HttpResponseMessage response = await PutLanguagesAsync(client, "fr", "ar");

        // Assert
        await AssertProblemAsync(response, HttpStatusCode.Forbidden, "user_not_registered");
        Assert.Equal(0, await CountUsersAsync());
    }

    [Fact]
    public async Task PutLanguages_MissingField_ReturnsValidationFailed()
    {
        // Arrange
        HttpClient client = factory.CreateSignedInClient();
        await GetMeIdAsync(client);

        // Act
        HttpResponseMessage response =
            await client.PutAsJsonAsync("/api/v1/me/languages", new { learningLanguage = "fr" });

        // Assert
        await AssertProblemAsync(response, HttpStatusCode.BadRequest, "validation_failed");
        using JsonDocument json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(json.RootElement.TryGetProperty("errors", out _));
    }

    private static Task<HttpResponseMessage> PutLanguagesAsync(HttpClient client, string learning, string translation) =>
        client.PutAsJsonAsync("/api/v1/me/languages",
            new { learningLanguage = learning, translationLanguage = translation });

    private static async Task AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using JsonDocument json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(code, json.RootElement.GetProperty("code").GetString());
        Assert.False(string.IsNullOrEmpty(json.RootElement.GetProperty("traceId").GetString()));
    }

    private static async Task<string> GetMeIdAsync(HttpClient client)
    {
        HttpResponseMessage response = await client.GetAsync("/api/v1/me");
        response.EnsureSuccessStatusCode();
        using JsonDocument json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("id").GetString()!;
    }

    private static async Task WaitForBlockedInsertsAsync(AppDbContext dbContext, int expected)
    {
        using CancellationTokenSource timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));

        // EF Core maps a scalar SQL result from a column named "Value".
        while (await dbContext.Database
                   .SqlQueryRaw<int>(
                       """
                       SELECT count(*)::int AS "Value" FROM pg_locks
                       WHERE NOT granted AND relation = 'users'::regclass
                       """)
                   .SingleAsync(timeout.Token) < expected)
        {
            await Task.Delay(20, timeout.Token);
        }
    }

    private async Task<int> CountUsersAsync()
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        AppDbContext dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await dbContext.Users.CountAsync();
    }
}
