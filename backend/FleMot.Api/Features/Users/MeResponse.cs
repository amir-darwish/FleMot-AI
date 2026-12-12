namespace FleMot.Api.Features.Users;

public sealed record MeResponse(
    Guid Id,
    string Plan,
    string LearningLanguage,
    string TranslationLanguage,
    LimitsResponse Limits,
    UsageResponse Usage,
    DateTime CreatedAt);

public sealed record LimitsResponse(int? MaxSavedWords, int ExamplesPerWord, int? SearchesPerDay);

public sealed record UsageResponse(int SavedWords, int SearchesToday);
