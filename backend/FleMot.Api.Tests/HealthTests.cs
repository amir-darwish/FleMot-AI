using System.Net;

using Microsoft.AspNetCore.Mvc.Testing;

namespace FleMot.Api.Tests;

public class HealthTests(FleMotApiFactory factory) : IClassFixture<FleMotApiFactory>
{
    [Fact]
    public async Task Health_WhenDatabaseIsReachable_ReturnsOk()
    {
        // Arrange
        HttpClient client = factory.CreateClient();

        // Act
        HttpResponseMessage response = await client.GetAsync("/health");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Health_WhenDatabaseIsUnreachable_ReturnsServiceUnavailable()
    {
        // Arrange
        using WebApplicationFactory<Program> unreachableDbFactory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                // A well-formed connection string, so the check fails because nothing listens on port 1,
                // not because the string cannot be parsed. Timeout keeps the test fast if the port hangs.
                builder.UseSetting("Postgres:ConnectionString",
                    "Host=127.0.0.1;Port=1;Username=x;Password=x;Database=x;Timeout=2");
                builder.UseSetting("Gemini:ApiKey", "unused");
                builder.UseSetting("Postgres:MigrateOnStartUp", "false");
            });
        HttpClient client = unreachableDbFactory.CreateClient();

        // Act
        HttpResponseMessage response = await client.GetAsync("/health");

        // Assert
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("Unhealthy", await response.Content.ReadAsStringAsync());
    }
}
