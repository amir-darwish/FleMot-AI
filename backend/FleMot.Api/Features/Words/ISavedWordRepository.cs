namespace FleMot.Api.Features.Words;

public interface ISavedWordRepository
{
    // Newest first, with each word entry loaded. Pages start at 1.
    Task<List<SavedWord>> ListPageAsync(Guid userId, int page, int pageSize, CancellationToken cancellationToken);

    Task<int> CountAsync(Guid userId, CancellationToken cancellationToken);

    // The user id is part of the search, so another user's word is never found.
    Task<SavedWord?> FindAsync(Guid id, Guid userId, CancellationToken cancellationToken);

    // Add and Remove only track the change. The service commits through IUnitOfWork (ADR 0001).
    void Add(SavedWord savedWord);

    void Remove(SavedWord savedWord);
}
