using FleMot.Api.Shared.Errors;

namespace FleMot.Api.Features.Users;

// Takes LanguageOptions, not IOptions<>, so the rule stays pure and a test builds its own options.
public static class LanguageRules
{
    // Exact, case-sensitive match: tags come from fixed lists in our own clients, so "FR" is a client bug to surface.
    public static void Validate(
        string learningLanguage,
        string translationLanguage,
        LanguageOptions options)
    {
        if (!options.SupportedLearningLanguages.Contains(learningLanguage) 
            || !options.SupportedTranslationLanguages.Contains(translationLanguage))
        {
            throw new UnsupportedLanguageException();
        }

        if (learningLanguage == translationLanguage)
        {
            throw new SameLanguageException();
        }
    }
}