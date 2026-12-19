using System.Net;
using System.Text.Json;

using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace FleMot.Api.Tests;

public class ExceptionHandlerTests
{
    [Fact]
    public async Task UnexpectedException_ReturnsInternalErrorProblemDetails()
    {
        // Arrange
        using WebApplicationFactory<Program> factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                // Required at startup but never used: this test does not touch the database.
                builder.UseSetting("Postgres:ConnectionString", "Host=unused");
                builder.UseSetting("Gemini:ApiKey", "unused");
                builder.UseSetting("Postgres:MigrateOnStartUp", "false");
                builder.ConfigureTestServices(services =>
                    services.AddControllers().AddApplicationPart(typeof(ThrowingController).Assembly));
            });
        HttpClient client = factory.CreateClient();

        // Act
        HttpResponseMessage response = await client.GetAsync("/test/throw");
        string body = await response.Content.ReadAsStringAsync();

        // Assert
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.DoesNotContain(ThrowingController.SecretMessage, body);

        using JsonDocument json = JsonDocument.Parse(body);
        Assert.Equal("internal_error", json.RootElement.GetProperty("code").GetString());
        Assert.False(string.IsNullOrEmpty(json.RootElement.GetProperty("traceId").GetString()));
    }
}
