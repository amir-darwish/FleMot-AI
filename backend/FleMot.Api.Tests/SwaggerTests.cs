using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace FleMot.Api.Tests;

public class SwaggerTests
{
    [Fact]
    public async Task Swagger_InProduction_ReturnsNotFound()
    {
        // Arrange
        using WebApplicationFactory<Program> factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder => builder.UseEnvironment("Production"));

        HttpClient client = factory.CreateClient();

        // Act 
        HttpResponseMessage response = await client.GetAsync("/swagger/index.html");

        // Assert
        Assert.Equal(System.Net.HttpStatusCode.NotFound, response.StatusCode);
    }
}