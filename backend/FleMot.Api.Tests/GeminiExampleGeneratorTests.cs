using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

using FleMot.Api.Features.Search;
using FleMot.Api.Infrastructure.Gemini;
using FleMot.Api.Shared.Errors;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace FleMot.Api.Tests;

public class GeminiExampleGeneratorTests
{
    private const string CompleteAnswer =
        """
        {
          "isValidWord": true,
          "correctedWord": null,
          "examples": [
            { "text": "Text 1", "translation": "Translation 1", "sense": "house" },
            { "text": "Text 2", "translation": "Translation 2", "sense": "house" },
            { "text": "Text 3", "translation": "Translation 3", "sense": "house" },
            { "text": "Text 4", "translation": "Translation 4", "sense": "home" }
          ]
        }
        """;

    [Fact]
    public async Task GenerateAsync_CompleteAnswer_ReturnsExamples()
    {
        // Arrange
        string requestBody = "";
        GeminiExampleGenerator generator = CreateGenerator(async request =>
        {
            requestBody = await request.Content!.ReadAsStringAsync();
            return GeminiAnswer(CompleteAnswer);
        });

        // Act
        GeneratedWord result = await generator.GenerateAsync("maison", "fr", "en", CancellationToken.None);

        // Assert
        Assert.True(result.IsValidWord);
        Assert.Null(result.CorrectedWord);
        Assert.Equal(4, result.Examples.Count);
        Assert.Equal(new GeneratedExample("Text 4", "Translation 4", "home"), result.Examples[3]);

        using JsonDocument json = JsonDocument.Parse(requestBody);
        string prompt = json.RootElement.GetProperty("contents")[0].GetProperty("parts")[0].GetProperty("text").GetString()!;
        Assert.Contains("<word>maison</word>", prompt);
        Assert.Contains("The learning language is French. The translation language is English.", prompt);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("""{ "isValidWord": true, "correctedWord": null, "examples": null }""")]
    [InlineData("""{ "isValidWord": true, "correctedWord": null, "examples": [] }""")]
    public async Task GenerateAsync_BadAnswer_ThrowsServiceUnavailable(string answer)
    {
        GeminiExampleGenerator generator = CreateGenerator(_ => Task.FromResult(GeminiAnswer(answer)));

        await Assert.ThrowsAsync<ServiceUnavailableException>(() =>
            generator.GenerateAsync("maison", "fr", "en", CancellationToken.None));
    }

    [Fact]
    public async Task GenerateAsync_ErrorStatus_ThrowsServiceUnavailable()
    {
        GeminiExampleGenerator generator = CreateGenerator(_ =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError)));

        await Assert.ThrowsAsync<ServiceUnavailableException>(() =>
            generator.GenerateAsync("maison", "fr", "en", CancellationToken.None));
    }

    [Fact]
    public async Task GenerateAsync_Timeout_ThrowsServiceUnavailable()
    {
        GeminiExampleGenerator generator = CreateGenerator(
            _ => new TaskCompletionSource<HttpResponseMessage>().Task,
            TimeSpan.FromMilliseconds(50));

        await Assert.ThrowsAsync<ServiceUnavailableException>(() =>
            generator.GenerateAsync("maison", "fr", "en", CancellationToken.None));
    }

    [Fact]
    public async Task GenerateAsync_ClientLeaves_StaysCanceled()
    {
        GeminiExampleGenerator generator = CreateGenerator(_ => new TaskCompletionSource<HttpResponseMessage>().Task);
        using CancellationTokenSource clientLeaves = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            generator.GenerateAsync("maison", "fr", "en", clientLeaves.Token));
    }

    private static GeminiExampleGenerator CreateGenerator(
        Func<HttpRequestMessage, Task<HttpResponseMessage>> respond,
        TimeSpan? timeout = null)
    {
        HttpClient httpClient = new HttpClient(new FakeHandler(respond))
        {
            BaseAddress = new Uri("https://gemini.test/"),
            Timeout = timeout ?? TimeSpan.FromSeconds(10),
        };
        GeminiOptions options = new GeminiOptions { ApiKey = "unused", Model = "test-model", ThinkingLevel = "low" };

        return new GeminiExampleGenerator(
            httpClient, Options.Create(options), NullLogger<GeminiExampleGenerator>.Instance);
    }

    // Gemini puts the JSON answer as a string inside its own JSON envelope.
    private static HttpResponseMessage GeminiAnswer(string answer) =>
        new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = JsonContent.Create(new
            {
                candidates = new[]
                {
                    new { content = new { parts = new[] { new { text = answer } } }, finishReason = "STOP" },
                },
                usageMetadata = new { promptTokenCount = 10, thoughtsTokenCount = 5, candidatesTokenCount = 20 },
            }),
        };

    private sealed class FakeHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> respond) : HttpMessageHandler
    {
        // WaitAsync gives the fake the behavior of a real network call: it stops when the token is canceled.
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) =>
            respond(request).WaitAsync(cancellationToken);
    }
}
