using System.Text;

namespace FleMot.Api.Features.Search;

public static class SearchWordRules
{
    public const int MaxLength = 50;

    // The result is part of the cache key: a change here makes existing word entries unreachable (ADR 0005).
    public static string Normalize(string word) =>
        word.Trim()
            .Replace('\u2019', '\'')
            .ToLowerInvariant()
            .Normalize(NormalizationForm.FormC);

    // Returns a bool, not an exception: a bad user word and a bad corrected word give different errors (ADR 0005).
    public static bool IsAllowed(string normalizedWord)
    {
        if (normalizedWord.Length > MaxLength)
        {
            return false;
        }

        bool hasLetter = false;
        foreach (char c in normalizedWord)
        {
            if (char.IsLetter(c))
            {
                hasLetter = true;
            }
            else if (c is not (' ' or '\'' or '-'))
            {
                return false;
            }
        }

        return hasLetter;
    }
}
