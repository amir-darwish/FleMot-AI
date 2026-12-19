namespace FleMot.Api.Features.Search;

public interface IExampleGenerator
{
    // Saved with each entry, to know later which entries to regenerate (ADR 0005).
    string Model { get; }

    int PromptVersion { get; }

    // The word must already be normalized and accepted by SearchWordRules: it goes into a prompt.
    Task<GeneratedWord> GenerateAsync(
        string word,
        string learningLanguage,
        string translationLanguage,
        CancellationToken cancellationToken);
}
