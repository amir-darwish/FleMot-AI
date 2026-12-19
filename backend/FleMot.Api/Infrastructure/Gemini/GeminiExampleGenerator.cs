using System.Globalization;
using System.Text.Json;

using FleMot.Api.Features.Search;
using FleMot.Api.Shared.Errors;

using Microsoft.Extensions.Options;

namespace FleMot.Api.Infrastructure.Gemini;

public sealed class GeminiExampleGenerator(
    HttpClient httpClient,
    IOptions<GeminiOptions> options,
    ILogger<GeminiExampleGenerator> logger) : IExampleGenerator
{
    // The model can return null or skip a field. These options turn that into a JsonException instead of a hidden null.
    private static readonly JsonSerializerOptions AnswerJsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
    {
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
    };

    public string Model => options.Value.Model;

    public int PromptVersion => GeminiPrompt.Version;

    public async Task<GeneratedWord> GenerateAsync(
        string word,
        string learningLanguage,
        string translationLanguage,
        CancellationToken cancellationToken)
    {
        string prompt = GeminiPrompt.Build(word, LanguageName(learningLanguage), LanguageName(translationLanguage));

        
        try
        {
            return await CallGeminiAsync(prompt, cancellationToken);
        }
        catch (Exception exception) when (
            exception is HttpRequestException or JsonException
            || (exception is TaskCanceledException && !cancellationToken.IsCancellationRequested))
        {
            logger.LogError(exception, "The Gemini call failed.");
            throw new ServiceUnavailableException();
        }
    }

    private async Task<GeneratedWord> CallGeminiAsync(string prompt, CancellationToken cancellationToken)
    {
        GeminiOptions geminiOptions = options.Value;
        object request = new
        {
            contents = new[] { new { parts = new[] { new { text = prompt } } } },
            generationConfig = new
            {
                thinkingConfig = new { thinkingLevel = geminiOptions.ThinkingLevel },
                responseFormat = new
                {
                    text = new { mimeType = "APPLICATION_JSON", schema = GeminiPrompt.ResponseSchema },
                },
            },
        };

        using HttpResponseMessage response = await httpClient.PostAsJsonAsync(
            $"models/{geminiOptions.Model}:generateContent", request, cancellationToken);
        response.EnsureSuccessStatusCode();

        GeminiResponse? body = await response.Content.ReadFromJsonAsync<GeminiResponse>(cancellationToken);
        logger.LogInformation(
            "Gemini tokens. Model: {Model}, prompt version: {PromptVersion}, input: {InputTokens}, thinking: {ThinkingTokens}, output: {OutputTokens}",
            geminiOptions.Model,
            GeminiPrompt.Version,
            body?.UsageMetadata?.PromptTokenCount,
            body?.UsageMetadata?.ThoughtsTokenCount,
            body?.UsageMetadata?.CandidatesTokenCount);

        // A blocked or cut answer has no text.
        Candidate? candidate = body?.Candidates?.FirstOrDefault();
        string? answer = candidate?.Content?.Parts?.FirstOrDefault()?.Text;
        GeneratedWord? generatedWord = answer is null
            ? null
            : JsonSerializer.Deserialize<GeneratedWord>(answer, AnswerJsonOptions);

        if (generatedWord is null || !GeneratedWordRules.IsComplete(generatedWord))
        {
            logger.LogError("Gemini gave an incomplete answer. Finish reason: {FinishReason}", candidate?.FinishReason);
            throw new ServiceUnavailableException();
        }

        return generatedWord;
    }

    private static string LanguageName(string languageTag) => CultureInfo.GetCultureInfo(languageTag).EnglishName;

    private sealed record GeminiResponse(Candidate[]? Candidates, UsageMetadata? UsageMetadata);

    private sealed record Candidate(Content? Content, string? FinishReason);

    private sealed record Content(Part[]? Parts);

    private sealed record Part(string? Text);

    private sealed record UsageMetadata(int? PromptTokenCount, int? ThoughtsTokenCount, int? CandidatesTokenCount);
}
