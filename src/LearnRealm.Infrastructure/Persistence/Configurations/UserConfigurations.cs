using LearnRealm.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LearnRealm.Infrastructure.Persistence.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.UserName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Email).HasMaxLength(320).IsRequired();
        builder.Property(x => x.Role).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.HasIndex(x => x.UserName).IsUnique();
        builder.HasIndex(x => x.Email).IsUnique();
        builder.Property(x => x.ExperiencePoints).HasDefaultValue(0);
        builder.Property(x => x.Coins).HasDefaultValue(0);
        builder.Property(x => x.Hearts).HasDefaultValue(5);
        builder.Property(x => x.CurrentDifficulty).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.ConsecutiveCorrectAnswers).HasDefaultValue(0);
        builder.Property(x => x.AdaptiveConsecutiveCorrectAnswers).HasDefaultValue(0);
        builder.Property(x => x.ConsecutiveWrongAnswers).HasDefaultValue(0);
        builder.Property(x => x.CreatedAtUtc).IsRequired();
        builder.HasOne(x => x.Profile)
            .WithOne(x => x.User)
            .HasForeignKey<Profile>(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Streak)
            .WithOne(x => x.User)
            .HasForeignKey<Streak>(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.ToTable(t => t.HasCheckConstraint("CK_Users_Hearts", "[Hearts] BETWEEN 0 AND 5"));
        builder.ToTable(t => t.HasCheckConstraint(
            "CK_Users_ConsecutiveCorrectAnswers",
            "[ConsecutiveCorrectAnswers] >= 0"));
        builder.ToTable(t => t.HasCheckConstraint(
            "CK_Users_AdaptiveConsecutiveCorrectAnswers",
            "[AdaptiveConsecutiveCorrectAnswers] >= 0"));
        builder.ToTable(t => t.HasCheckConstraint(
            "CK_Users_ConsecutiveWrongAnswers",
            "[ConsecutiveWrongAnswers] >= 0"));
    }
}

internal sealed class ProfileConfiguration : IEntityTypeConfiguration<Profile>
{
    public void Configure(EntityTypeBuilder<Profile> builder)
    {
        builder.ToTable("Profiles");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.DisplayName).HasMaxLength(80).IsRequired();
        builder.Property(x => x.AvatarUrl).HasMaxLength(2048);
        builder.Property(x => x.Biography).HasMaxLength(1000);
    }
}

internal sealed class WorldConfiguration : IEntityTypeConfiguration<World>
{
    public void Configure(EntityTypeBuilder<World> builder)
    {
        builder.ToTable("Worlds");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.Property(x => x.Slug).HasMaxLength(140).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(2000).IsRequired();
        builder.Property(x => x.Subject).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.HasIndex(x => x.Slug).IsUnique();
        builder.HasIndex(x => new { x.IsPublished, x.SortOrder });
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ClassConfiguration : IEntityTypeConfiguration<Class>
{
    public void Configure(EntityTypeBuilder<Class> builder)
    {
        builder.ToTable("Classes");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(120).IsRequired();
        builder.Property(x => x.JoinCode).HasMaxLength(20);
        builder.HasIndex(x => x.JoinCode).IsUnique().HasFilter("[JoinCode] IS NOT NULL");
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(x => x.TeacherUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
