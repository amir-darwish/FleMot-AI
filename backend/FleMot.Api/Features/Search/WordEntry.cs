namespace FleMot.Api.Features.Search;

public sealed class WordEntry
{
    public Guid Id { get; private set; }
    public string Word { get; private set; }
    public string LearningLanguage { get; private set; }
    public string TranslationLanguage { get; private set; }
    public List<GeneratedExample> Examples { get; private set; } = [];
    public string Model { get; private set; }
    public int PromptVersion { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public WordEntry(
        string word,
        string learningLanguage,
        string translationLanguage,
        IReadOnlyList<GeneratedExample> examples,
        string model,
        int promptVersion)
        : this(word, learningLanguage, translationLanguage, model, promptVersion)
    {
        Examples = [.. examples];
    }

    // For EF Core: it cannot pass a JSON collection to a constructor, so it sets Examples after this one.
    private WordEntry(
        string word,
        string learningLanguage,
        string translationLanguage,
        string model,
        int promptVersion)
    {
        Id = Guid.CreateVersion7();
        Word = word;
        LearningLanguage = learningLanguage;
        TranslationLanguage = translationLanguage;
        Model = model;
        PromptVersion = promptVersion;
        CreatedAt = DateTime.UtcNow;
    }
}
