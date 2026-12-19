using FleMot.Api.Features.Search;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FleMot.Api.Infrastructure.Db.Configurations;

public sealed class WordEntryConfiguration : IEntityTypeConfiguration<WordEntry>
{
    public void Configure(EntityTypeBuilder<WordEntry> builder)
    {
        builder.ToTable("word_entries");

        builder.HasKey(entry => entry.Id)
            .HasName("pk_word_entries");

        // The WordEntry constructor creates the id, so the database never generates one.
        builder.Property(entry => entry.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(entry => entry.Word)
            .HasColumnName("word")
            .HasMaxLength(SearchWordRules.MaxLength);

        // 35 characters is the length RFC 5646 asks every BCP 47 tag implementation to support.
        builder.Property(entry => entry.LearningLanguage)
            .HasColumnName("learning_language")
            .HasMaxLength(35);

        builder.Property(entry => entry.TranslationLanguage)
            .HasColumnName("translation_language")
            .HasMaxLength(35);

        // The cache key. Model and prompt version stay out, or a new prompt would pay for every word again (ADR 0005).
        builder.HasIndex(entry => new { entry.Word, entry.LearningLanguage, entry.TranslationLanguage })
            .IsUnique()
            .HasDatabaseName("ux_word_entries_word_languages");

        // One jsonb column: the examples are always read together and never searched.
        builder.ComplexCollection(entry => entry.Examples, examples => examples.ToJson("examples"));

        builder.Property(entry => entry.Model)
            .HasColumnName("model")
            .HasMaxLength(100);

        builder.Property(entry => entry.PromptVersion)
            .HasColumnName("prompt_version");

        builder.Property(entry => entry.CreatedAt)
            .HasColumnName("created_at");
    }
}
