using System.Net;
using System.Text.Json;

using FleMot.Api.Infrastructure.Db;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace FleMot.Api.Tests;

public class UsersTests(FleMotApiFactory factory) : IClassFixture<FleMotApiFactory>, IAsyncLifetime
{
    // xUnit creates a new instance of this class for each test, so every test starts from an empty table.
    public Task InitializeAsync() => factory.ResetDatabaseAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task GetMe_FirstCall_CreatesUserWithDefaults()
    {
        // Arrange
        HttpClient client = CreateSignedInClient();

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
        HttpClient client = CreateSignedInClient();

        // Act
        string firstId = await GetMeIdAsync(client);
        string secondId = await GetMeIdAsync(client);

        // Assert
        Assert.Equal(firstId, secondId);
        Assert.Equal(1, await CountUsersAsync());
    }

    // TestAuthHandler signs every request in with the same uid, so two calls are the same user.
    private HttpClient CreateSignedInClient() =>
        factory.WithWebHostBuilder(builder =>
                builder.ConfigureTestServices(services =>
                    services.AddAuthentication("Test")
                        .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>("Test", _ => { })))
            .CreateClient();

    private static async Task<string> GetMeIdAsync(HttpClient client)
    {
        HttpResponseMessage response = await client.GetAsync("/api/v1/me");
        response.EnsureSuccessStatusCode();
        using JsonDocument json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("id").GetString()!;
    }

    private async Task<int> CountUsersAsync()
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        AppDbContext dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await dbContext.Users.CountAsync();
    }
}
