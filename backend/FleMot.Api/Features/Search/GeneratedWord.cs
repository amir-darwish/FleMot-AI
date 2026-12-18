namespace FleMot.Api.Features.Search;

// When the word is not valid but CorrectedWord is set, the examples are for CorrectedWord (ADR 0005).
public sealed record GeneratedWord(
    bool IsValidWord,
    string? CorrectedWord,
    IReadOnlyList<GeneratedExample> Examples);

public sealed record GeneratedExample(string Text, string Translation, string Sense);
