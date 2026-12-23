namespace FleMot.Api.Features.Search;

public interface IWordEntryRepository
{
    // The word must already be normalized: it is compared exactly.
    Task<WordEntry?> FindAsync(
        string word,
        string learningLanguage,
        string translationLanguage,
        CancellationToken cancellationToken);

    Task<WordEntry?> FindByIdAsync(Guid id, CancellationToken cancellationToken);

    // Only tracks the entry. The service commits through IUnitOfWork (ADR 0001).
    void Add(WordEntry wordEntry);
}
