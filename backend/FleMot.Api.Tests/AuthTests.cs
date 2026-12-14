using System.Net;
using System.Net.Http.Headers;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;

using FleMot.Api.Shared.Auth;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace FleMot.Api.Tests;

public class AuthTests(FleMotApiFactory factory) : IClassFixture<FleMotApiFactory>
{
    [Fact]
    public async Task GetMe_NoToken_ReturnsUnauthorizedProblem()
    {
        // Arrange
        HttpClient client = factory.CreateClient();

        // Act
        HttpResponseMessage response = await client.GetAsync("/api/v1/me");

        // Assert
        await AssertUnauthorizedProblemAsync(response);
    }

    [Fact]
    public async Task GetMe_TokenSignedWithUnknownKey_ReturnsUnauthorizedProblem()
    {
        // Arrange
        HttpClient client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", CreateTokenSignedWithUnknownKey());

        // Act
        HttpResponseMessage response = await client.GetAsync("/api/v1/me");

        // Assert
        await AssertUnauthorizedProblemAsync(response);
    }

    // Issuer, audience and lifetime are valid, so the signature is the only reason the API can reject it (gotcha 8).
    private string CreateTokenSignedWithUnknownKey()
    {
        string projectId = factory.Services.GetRequiredService<IOptions<FirebaseOptions>>().Value.ProjectId;
        SymmetricSecurityKey unknownKey = new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(32));

        SecurityTokenDescriptor descriptor = new SecurityTokenDescriptor
        {
            Issuer = $"https://securetoken.google.com/{projectId}",
            Audience = projectId,
            Subject = new ClaimsIdentity([new Claim("sub", "some-uid")]),
            Expires = DateTime.UtcNow.AddMinutes(30),
            SigningCredentials = new SigningCredentials(unknownKey, SecurityAlgorithms.HmacSha256),
        };

        return new JsonWebTokenHandler().CreateToken(descriptor);
    }

    private static async Task AssertUnauthorizedProblemAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        using JsonDocument json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("unauthorized", json.RootElement.GetProperty("code").GetString());
    }
}
