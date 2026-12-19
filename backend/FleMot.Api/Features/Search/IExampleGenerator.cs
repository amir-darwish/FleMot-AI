namespace FleMot.Api.Features.Search;

public interface IExampleGenerator
{
    // The word must already be normalized and accepted by SearchWordRules: it goes into a prompt.
    Task<GeneratedWord> GenerateAsync(
        string word,
        string learningLanguage,
        string translationLanguage,
        CancellationToken cancellationToken);
}
