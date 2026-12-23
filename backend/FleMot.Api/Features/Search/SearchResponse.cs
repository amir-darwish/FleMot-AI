namespace FleMot.Api.Features.Search;

public sealed record SearchResponse(
    Guid WordEntryId,
    string Word,
    string? CorrectedFrom,
    string LearningLanguage,
    string TranslationLanguage,
    IReadOnlyList<ExampleResponse> Examples);

public sealed record ExampleResponse(
    string Text,
    string TextLanguage,
    string Translation,
    string TranslationLanguage,
    string Sense)
{
    // Shared by search and saved words, so both cut the examples to the plan in the same way.
    public static IReadOnlyList<ExampleResponse> FromEntry(WordEntry entry, int count) =>
        entry.Examples
            .Take(count)
            .Select(example => new ExampleResponse(
                example.Text,
                entry.LearningLanguage,
                example.Translation,
                entry.TranslationLanguage,
                example.Sense))
            .ToList();
}
