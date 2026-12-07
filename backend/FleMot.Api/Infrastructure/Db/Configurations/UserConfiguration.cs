using FleMot.Api.Features.Users;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FleMot.Api.Infrastructure.Db.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        // The CHECK constraint rejects a typo in the manual premium update (ADR 0004).
        builder.ToTable("users", table =>
            table.HasCheckConstraint("ck_users_plan", "plan IN ('standard', 'premium')"));

        builder.HasKey(user => user.Id)
            .HasName("pk_users");

        // The User constructor creates the id, so the database never generates one.
        builder.Property(user => user.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        // Firebase uids are at most 128 characters.
        builder.Property(user => user.FirebaseUid)
            .HasColumnName("firebase_uid")
            .HasMaxLength(128);

        builder.HasIndex(user => user.FirebaseUid)
            .IsUnique()
            .HasDatabaseName("ux_users_firebase_uid");

        builder.Property(user => user.Plan)
            .HasColumnName("plan")
            .HasMaxLength(20)
            .HasConversion(
                plan => plan.ToString().ToLowerInvariant(),
                value => Enum.Parse<Plan>(value, true));

        // 35 characters is the length RFC 5646 asks every BCP 47 tag implementation to support.
        builder.Property(user => user.LearningLanguage)
            .HasColumnName("learning_language")
            .HasMaxLength(35);

        builder.Property(user => user.TranslationLanguage)
            .HasColumnName("translation_language")
            .HasMaxLength(35);

        builder.Property(user => user.CreatedAt)
            .HasColumnName("created_at");
    }
}
