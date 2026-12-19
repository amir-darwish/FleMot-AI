using System.ComponentModel.DataAnnotations;

namespace FleMot.Api.Infrastructure.Gemini;

public sealed class GeminiOptions
{
    public const string SectionName = "Gemini";

    [Required]
    public string ApiKey { get; init; } = string.Empty;

    [Required]
    public string Model { get; init; } = string.Empty;

    [Required]
    public string ThinkingLevel { get; init; } = string.Empty;

    [Range(1, 120)]
    public int TimeoutSeconds { get; init; }
}
