using FleMot.Api.Features.Search;

namespace FleMot.Api.Features.Words;

public sealed record SavedWordResponse(
    Guid Id,
    DateTime SavedAt,
    string Word,
    string LearningLanguage,
    string TranslationLanguage,
    IReadOnlyList<ExampleResponse> Examples);
