using FleMot.Api.Features.Search;
using FleMot.Api.Features.Users;
using FleMot.Api.Features.Words;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FleMot.Api.Infrastructure.Db.Configurations;

public sealed class SavedWordConfiguration : IEntityTypeConfiguration<SavedWord>
{
    public void Configure(EntityTypeBuilder<SavedWord> builder)
    {
        builder.ToTable("saved_words");

        builder.HasKey(savedWord => savedWord.Id)
            .HasName("pk_saved_words");

        // The SavedWord constructor creates the id, so the database never generates one.
        builder.Property(savedWord => savedWord.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(savedWord => savedWord.UserId)
            .HasColumnName("user_id");

        builder.Property(savedWord => savedWord.WordEntryId)
            .HasColumnName("word_entry_id");

        builder.Property(savedWord => savedWord.SavedAt)
            .HasColumnName("saved_at");

        // user_id comes first, so this index also serves "all the words of one user".
        builder.HasIndex(savedWord => new { savedWord.UserId, savedWord.WordEntryId })
            .IsUnique()
            .HasDatabaseName("ux_saved_words_user_word_entry");

        // Without it, deleting a word entry would scan the whole table to look for saved words.
        builder.HasIndex(savedWord => savedWord.WordEntryId)
            .HasDatabaseName("ix_saved_words_word_entry_id");

        builder.HasOne<WordEntry>()
            .WithMany()
            .HasForeignKey(savedWord => savedWord.WordEntryId)
            .OnDelete(DeleteBehavior.Restrict)
            .HasConstraintName("fk_saved_words_word_entries");
        
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(savedWord => savedWord.UserId)
            .OnDelete(DeleteBehavior.Cascade)
            .HasConstraintName("fk_saved_words_users");
    }
}
