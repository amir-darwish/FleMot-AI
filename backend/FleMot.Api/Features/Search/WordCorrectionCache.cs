using Microsoft.Extensions.Caching.Memory;

namespace FleMot.Api.Features.Search;

// In memory, not in the database: losing it on a restart costs one more generator call per word (ADR 0005).
public sealed class WordCorrectionCache(IMemoryCache memoryCache, ILogger<WordCorrectionCache> logger)
{
    // A wrong verdict blocks a real word for everyone, so it must not stay forever.
    private static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

    // True with a null correctedWord means: already checked, and it is not a word.
    public bool TryGet(string word, string learningLanguage, out string? correctedWord) =>
        memoryCache.TryGetValue(new CacheKey(word, learningLanguage), out correctedWord);

    public void Save(string word, string learningLanguage, string? correctedWord)
    {
        memoryCache.Set(new CacheKey(word, learningLanguage), correctedWord, Lifetime);

        // The only way to find a wrong verdict. No user id, so the line does not say who typed the word.
        logger.LogInformation(
            "Word correction saved. Language: {LearningLanguage}, word: {Word}, corrected word: {CorrectedWord}",
            learningLanguage,
            word,
            correctedWord);
    }

    private sealed record CacheKey(string Word, string LearningLanguage);
}
