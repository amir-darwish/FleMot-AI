using FleMot.Api.Features.Words;

using Microsoft.EntityFrameworkCore;

namespace FleMot.Api.Infrastructure.Db;

public sealed class SavedWordRepository(AppDbContext dbContext) : ISavedWordRepository
{
    public Task<List<SavedWord>> ListPageAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        return dbContext.SavedWords.AsNoTracking()
            .Include(savedWord => savedWord.WordEntry)
            .Where(savedWord => savedWord.UserId == userId)
            .OrderByDescending(savedWord => savedWord.SavedAt)
            // Without a tie-breaker, two words saved at the same time could swap places between two pages.
            .ThenByDescending(savedWord => savedWord.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }

    public Task<int> CountAsync(Guid userId, CancellationToken cancellationToken) =>
        dbContext.SavedWords.CountAsync(savedWord => savedWord.UserId == userId, cancellationToken);

    public void Add(SavedWord savedWord) => dbContext.SavedWords.Add(savedWord);
}
