using FleMot.Api.Features.Search;

namespace FleMot.Api.Features.Words;

public sealed class SavedWord
{
    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Guid WordEntryId { get; private set; }
    public DateTime SavedAt { get; private set; }

    // Null unless the query loads it with Include.
    public WordEntry WordEntry { get; private set; } = null!;

    // Parameter names match the property names, so EF Core also uses this constructor when it reads a row.
    public SavedWord(Guid userId, Guid wordEntryId)
    {
        Id = Guid.CreateVersion7();
        UserId = userId;
        WordEntryId = wordEntryId;
        SavedAt = DateTime.UtcNow;
    }
}
