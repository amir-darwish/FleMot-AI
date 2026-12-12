using System.ComponentModel.DataAnnotations;

namespace FleMot.Api.Features.Users;

public sealed class LanguageOptions
{
    public const string SectionName = "Languages";

    [MinLength(1)]
    public string[] SupportedLearningLanguages { get; init; } = [];

    [MinLength(1)]
    public string[] SupportedTranslationLanguages { get; init; } = [];

    [Required]
    public string DefaultLearningLanguage { get; init; } = string.Empty;

    [Required]
    public string DefaultTranslationLanguage { get; init; } = string.Empty;
}
