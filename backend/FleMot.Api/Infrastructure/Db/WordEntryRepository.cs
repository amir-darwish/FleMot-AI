using FleMot.Api.Features.Search;

using Microsoft.EntityFrameworkCore;

namespace FleMot.Api.Infrastructure.Db;

public sealed class WordEntryRepository(AppDbContext dbContext) : IWordEntryRepository
{
    public Task<WordEntry?> FindAsync(
        string word,
        string learningLanguage,
        string translationLanguage,
        CancellationToken cancellationToken) =>
        dbContext.WordEntries.SingleOrDefaultAsync(
            entry => entry.Word == word
                && entry.LearningLanguage == learningLanguage
                && entry.TranslationLanguage == translationLanguage,
            cancellationToken);

    public Task<WordEntry?> FindByIdAsync(Guid id, CancellationToken cancellationToken) =>
        dbContext.WordEntries.SingleOrDefaultAsync(entry => entry.Id == id, cancellationToken);

    public void Add(WordEntry wordEntry) => dbContext.WordEntries.Add(wordEntry);
}
