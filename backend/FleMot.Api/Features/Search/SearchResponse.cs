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
    string Sense);
