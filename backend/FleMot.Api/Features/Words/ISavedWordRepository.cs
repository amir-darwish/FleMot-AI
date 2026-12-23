namespace FleMot.Api.Features.Words;

public interface ISavedWordRepository
{
    // Newest first, with each word entry loaded. Pages start at 1.
    Task<List<SavedWord>> ListPageAsync(Guid userId, int page, int pageSize, CancellationToken cancellationToken);

    Task<int> CountAsync(Guid userId, CancellationToken cancellationToken);

    // Only tracks the saved word. The service commits through IUnitOfWork (ADR 0001).
    void Add(SavedWord savedWord);
}
