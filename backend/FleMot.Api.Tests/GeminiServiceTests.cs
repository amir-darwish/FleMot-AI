using System.Net;
using System.Text.Json;

using FleMot.Api.Models.DTOs; 
using FleMot.Api.Models.Gemini;
using FleMot.Api.Services;

using Microsoft.Extensions.Configuration;

using Moq;
using Moq.Contrib.HttpClient;

namespace FleMot.Api.Tests;

public class GeminiServiceTests
{
    [Fact]
    public async Task GetExamplesAsync_ShouldReturnCorrectDto_WhenApiCallIsSuccessful()
    {
        Mock<IConfiguration> mockConfiguration = new Mock<IConfiguration>();
        mockConfiguration.Setup(config => config["GEMINI_API_KEY"]).Returns("fake-api-key");

        ExamplesDto fakeExamplesDto = new ExamplesDto(new[]
        {
            new ExamplePairDto("Ceci est une phrase.", "This is a sentence.")
        });

        string fakeGeminiText = JsonSerializer.Serialize(fakeExamplesDto);
        GeminiResponse fakeApiResponse = new GeminiResponse(
            new Candidate[] { new Candidate(new Content(new Part[] { new Part($"```json\n{fakeGeminiText}\n```") })) }
        );
        string fakeJsonPayload = JsonSerializer.Serialize(fakeApiResponse);

        Mock<HttpMessageHandler> handler = new Mock<HttpMessageHandler>();
        HttpClient httpClient = handler.CreateClient();


        string expectedFullUrl = "https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash-lite:generateContent?key=fake-api-key";

        handler.SetupRequest(HttpMethod.Post, expectedFullUrl)
            .ReturnsResponse(HttpStatusCode.OK, new StringContent(fakeJsonPayload));
        GeminiService geminiService = new GeminiService(httpClient, mockConfiguration.Object);

        ExamplePairDto[] result = await geminiService.GetExamplesAsync("test", 1);

        Assert.NotNull(result);
        Assert.Single(result);
        Assert.Equal("Ceci est une phrase.", result[0].Sentence);
        Assert.Equal("This is a sentence.", result[0].Translation);
    }
}