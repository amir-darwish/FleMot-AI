using FleMot.Api.Features.Users;
using FleMot.Api.Shared.Errors;
using FleMot.Api.Shared.Persistence;

using Microsoft.Extensions.Options;

namespace FleMot.Api.Features.Search;

public sealed class SearchService(
    IUserRepository userRepository,
    IWordEntryRepository wordEntryRepository,
    IUnitOfWork unitOfWork,
    IExampleGenerator exampleGenerator,
    WordCorrectionCache correctionCache,
    DailySearchCounter searchCounter,
    IOptions<LanguageOptions> languageOptions,
    IOptions<PlanLimitsOptions> planLimitsOptions,
    ILogger<SearchService> logger)
{
    public async Task<SearchResponse> SearchAsync(
        string firebaseUid,
        string typedWord,
        string? requestedLearningLanguage,
        string? requestedTranslationLanguage,
        CancellationToken cancellationToken)
    {
        User user = await userRepository.FindByFirebaseUidAsync(firebaseUid, cancellationToken)
            ?? throw new UserNotRegisteredException();

        string learningLanguage = requestedLearningLanguage ?? user.LearningLanguage;
        string translationLanguage = requestedTranslationLanguage ?? user.TranslationLanguage;
        LanguageRules.Validate(learningLanguage, translationLanguage, languageOptions.Value);

        string word = SearchWordRules.Normalize(typedWord);
        if (!SearchWordRules.IsAllowed(word))
        {
            throw new InvalidWordException();
        }

        WordEntry entry = await FindOrGenerateAsync(
            user, word, learningLanguage, translationLanguage, cancellationToken);
        searchCounter.Record(user.Id, entry.Word, learningLanguage, translationLanguage);

        // Different words mean the generator corrected a spelling mistake. A correction is never hidden (ADR 0005).
        string? correctedFrom = entry.Word == word ? null : typedWord;
        int exampleCount = planLimitsOptions.Value.For(user.Plan).ExamplesPerWord;
        return ToResponse(entry, correctedFrom, exampleCount);
    }

    private async Task<WordEntry> FindOrGenerateAsync(
        User user,
        string word,
        string learningLanguage,
        string translationLanguage,
        CancellationToken cancellationToken)
    {
        WordEntry? cachedEntry = await wordEntryRepository.FindAsync(
            word, learningLanguage, translationLanguage, cancellationToken);
        if (cachedEntry is not null)
        {
            EnsureCanSearch(user, cachedEntry.Word, learningLanguage, translationLanguage);
            logger.LogInformation("Word cache hit. Entry: {WordEntryId}", cachedEntry.Id);
            return cachedEntry;
        }

        if (correctionCache.TryGet(word, learningLanguage, out string? knownCorrection))
        {
            if (knownCorrection is null)
            {
                throw new InvalidWordException();
            }

            WordEntry? knownEntry = await wordEntryRepository.FindAsync(knownCorrection, learningLanguage, translationLanguage, cancellationToken);
            if (knownEntry is not null)
            {
                EnsureCanSearch(user, knownEntry.Word, learningLanguage, translationLanguage);
                return knownEntry;
            }

            // With no entry yet, the search goes on: the generator corrects the word again and creates the entry.
        }

        // Before the paid call. A known correction is checked under the word it will be counted as.
        EnsureCanSearch(user, knownCorrection ?? word, learningLanguage, translationLanguage);

        logger.LogInformation(
            "Word cache miss. Languages: {LearningLanguage} to {TranslationLanguage}",
            learningLanguage,
            translationLanguage);

        // From here on the call is paid, so a client that leaves must not stop the work.
        // Otherwise the word is never saved, and the same search could be paid and cancelled again and again.
        GeneratedWord generatedWord = await exampleGenerator.GenerateAsync(
            word, learningLanguage, translationLanguage, CancellationToken.None);

        string? wordToSave = ChooseWordToSave(word, generatedWord);
        RecordPaidSearch(user.Id, word, wordToSave, learningLanguage, translationLanguage);
        if (wordToSave != word)
        {
            // Before the throw and the early return below, so every answer is remembered.
            correctionCache.Save(word, learningLanguage, wordToSave);

            if (wordToSave is null)
            {
                throw new InvalidWordException();
            }

            // The corrected word is often cached already, and an expected case must not go through an exception.
            WordEntry? correctedEntry = await wordEntryRepository.FindAsync(
                wordToSave, learningLanguage, translationLanguage, CancellationToken.None);
            if (correctedEntry is not null)
            {
                return correctedEntry;
            }
        }

        WordEntry newEntry = new WordEntry(
            wordToSave,
            learningLanguage,
            translationLanguage,
            generatedWord.Examples,
            exampleGenerator.Model,
            exampleGenerator.PromptVersion);
        return await SaveOrReadExistingAsync(newEntry, CancellationToken.None);
    }

    // Every paid call must use up one search, even when the word it resolves to is already counted (docs/api-v1.md).
    private void RecordPaidSearch(
        Guid userId,
        string typedWord,
        string? resolvedWord,
        string learningLanguage,
        string translationLanguage)
    {
        string wordToCount = resolvedWord ?? typedWord;
        bool isNewToday = searchCounter.Record(userId, wordToCount, learningLanguage, translationLanguage);
        if (!isNewToday)
        {
            searchCounter.Record(userId, typedWord, learningLanguage, translationLanguage);
        }
    }

    // Also checked on cache hits: the limit counts every distinct word, not only the generated ones (docs/api-v1.md).
    private void EnsureCanSearch(User user, string word, string learningLanguage, string translationLanguage)
    {
        int dailyLimit = planLimitsOptions.Value.For(user.Plan).SearchesPerDay;
        if (!searchCounter.IsAllowed(user.Id, word, learningLanguage, translationLanguage, dailyLimit))
        {
            throw new DailySearchLimitReachedException(searchCounter.TimeUntilNextDay());
        }
    }

    // Returns the word the examples are for, or null when there is none.
    private static string? ChooseWordToSave(string word, GeneratedWord generatedWord)
    {
        if (generatedWord.IsValidWord)
        {
            return word;
        }

        if (generatedWord.CorrectedWord is null)
        {
            return null;
        }

        string correctedWord = SearchWordRules.Normalize(generatedWord.CorrectedWord);
        return SearchWordRules.IsAllowed(correctedWord) ? correctedWord : null;
    }

    private async Task<WordEntry> SaveOrReadExistingAsync(WordEntry newEntry, CancellationToken cancellationToken)
    {
        wordEntryRepository.Add(newEntry);

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return newEntry;
        }
        catch (WordEntryAlreadyExistsException)
        {
            // Another search saved the word while we waited for the generator, so its row is the real one.
            return await wordEntryRepository.FindAsync(
                    newEntry.Word, newEntry.LearningLanguage, newEntry.TranslationLanguage, cancellationToken)
                ?? throw new InvalidOperationException("The entry exists according to the unique index but was not found.");
        }
    }

    private static SearchResponse ToResponse(WordEntry entry, string? correctedFrom, int exampleCount) =>
        new SearchResponse(
            entry.Id,
            entry.Word,
            correctedFrom,
            entry.LearningLanguage,
            entry.TranslationLanguage,
            entry.Examples
                .Take(exampleCount)
                .Select(example => new ExampleResponse(
                    example.Text,
                    entry.LearningLanguage,
                    example.Translation,
                    entry.TranslationLanguage,
                    example.Sense))
                .ToList());
}
