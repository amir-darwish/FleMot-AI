using FleMot.Api.Features.Words;

namespace FleMot.Api.Infrastructure.Db;

public sealed class SavedWordRepository(AppDbContext dbContext) : ISavedWordRepository
{
    public void Add(SavedWord savedWord) => dbContext.SavedWords.Add(savedWord);
}
