using FleMot.Api.Features.Users;
using FleMot.Api.Shared.Errors;

namespace FleMot.Api.Tests;

public class LanguageRulesTests
{
    // "en" is in both lists, so a same-language case can be tested without also being unsupported.
    private static readonly LanguageOptions Options = new LanguageOptions
    {
        SupportedLearningLanguages = ["fr", "en"],
        SupportedTranslationLanguages = ["en", "ar"],
        DefaultLearningLanguage = "fr",
        DefaultTranslationLanguage = "en",
    };

    [Fact]
    public void Validate_UnsupportedLearningLanguage_ThrowsUnsupportedLanguage()
    {
        Assert.Throws<UnsupportedLanguageException>(() => LanguageRules.Validate("de", "ar", Options));
    }

    [Fact]
    public void Validate_UnsupportedTranslationLanguage_ThrowsUnsupportedLanguage()
    {
        Assert.Throws<UnsupportedLanguageException>(() => LanguageRules.Validate("fr", "de", Options));
    }

    [Fact]
    public void Validate_UpperCaseTag_ThrowsUnsupportedLanguage()
    {
        Assert.Throws<UnsupportedLanguageException>(() => LanguageRules.Validate("FR", "ar", Options));
    }

    [Fact]
    public void Validate_SameLanguage_ThrowsSameLanguage()
    {
        Assert.Throws<SameLanguageException>(() => LanguageRules.Validate("en", "en", Options));
    }

    [Fact]
    public void Validate_SupportedDifferentLanguages_DoesNotThrow()
    {
        Exception? exception = Record.Exception(() => LanguageRules.Validate("fr", "ar", Options));

        Assert.Null(exception);
    }
}
