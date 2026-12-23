namespace FleMot.Api.Features.Words;

public interface ISavedWordRepository
{
    // Only tracks the saved word. The service commits through IUnitOfWork (ADR 0001).
    void Add(SavedWord savedWord);
}
