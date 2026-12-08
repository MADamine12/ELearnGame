using LearnRealm.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LearnRealm.Infrastructure.Persistence.Configurations;

internal sealed class QuestConfiguration : IEntityTypeConfiguration<Quest>
{
    public void Configure(EntityTypeBuilder<Quest> builder)
    {
        builder.ToTable("Quests");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(160).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(3000).IsRequired();
        builder.Property(x => x.Difficulty).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.HasIndex(x => new { x.WorldId, x.SortOrder }).IsUnique();
        builder.HasOne(x => x.World).WithMany(x => x.Quests).HasForeignKey(x => x.WorldId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.ToTable(t => t.HasCheckConstraint(
            "CK_Quests_BossHealth",
            "[BossHealth] IS NULL OR [BossHealth] > 0"));
        builder.ToTable(t => t.HasCheckConstraint(
            "CK_Quests_TimeLimitSeconds",
            "[TimeLimitSeconds] IS NULL OR [TimeLimitSeconds] > 0"));
    }
}

internal sealed class QuestionConfiguration : IEntityTypeConfiguration<Question>
{
    public void Configure(EntityTypeBuilder<Question> builder)
    {
        builder.ToTable("Questions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Prompt).HasMaxLength(4000).IsRequired();
        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(x => x.Difficulty).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Explanation).HasMaxLength(4000);
        builder.Property(x => x.CorrectAnswer).HasMaxLength(2000);
        builder.HasIndex(x => new { x.QuestId, x.SortOrder }).IsUnique();
        builder.HasOne(x => x.Quest).WithMany(x => x.Questions).HasForeignKey(x => x.QuestId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.ToTable(t => t.HasCheckConstraint("CK_Questions_TimeLimitSeconds", "[TimeLimitSeconds] > 0"));
    }
}

internal sealed class AnswerOptionConfiguration : IEntityTypeConfiguration<AnswerOption>
{
    public void Configure(EntityTypeBuilder<AnswerOption> builder)
    {
        builder.ToTable("AnswerOptions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Text).HasMaxLength(2000).IsRequired();
        builder.HasIndex(x => new { x.QuestionId, x.SortOrder }).IsUnique();
        builder.HasOne(x => x.Question).WithMany(x => x.AnswerOptions).HasForeignKey(x => x.QuestionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class QuestionAttemptConfiguration : IEntityTypeConfiguration<QuestionAttempt>
{
    public void Configure(EntityTypeBuilder<QuestionAttempt> builder)
    {
        builder.ToTable("QuestionAttempts");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.SubmittedAnswer).HasMaxLength(4000);
        builder.HasIndex(x => new { x.UserId, x.QuestionId, x.AnsweredAtUtc });
        builder.HasOne(x => x.User).WithMany(x => x.QuestionAttempts).HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Question).WithMany(x => x.Attempts).HasForeignKey(x => x.QuestionId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.SelectedAnswerOption).WithMany().HasForeignKey(x => x.SelectedAnswerOptionId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(x => x.QuestionSession).WithMany().HasForeignKey(x => x.QuestionSessionId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(t => t.HasCheckConstraint(
            "CK_QuestionAttempts_DurationMilliseconds",
            "[DurationMilliseconds] >= 0"));
        builder.ToTable(t => t.HasCheckConstraint(
            "CK_QuestionAttempts_ReviewIntervalDays",
            "[ReviewIntervalDays] >= 0"));
    }
}

internal sealed class QuestionSessionConfiguration : IEntityTypeConfiguration<QuestionSession>
{
    public void Configure(EntityTypeBuilder<QuestionSession> builder)
    {
        builder.ToTable("QuestionSessions");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.UserId, x.QuestionId, x.StartedAtUtc });
        builder.HasIndex(x => new { x.UserId, x.QuestionId, x.ConsumedAtUtc });
        builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Question).WithMany().HasForeignKey(x => x.QuestionId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(t => t.HasCheckConstraint(
            "CK_QuestionSessions_Expiration",
            "[ExpiresAtUtc] > [StartedAtUtc]"));
    }
}

internal sealed class QuestProgressConfiguration : IEntityTypeConfiguration<QuestProgress>
{
    public void Configure(EntityTypeBuilder<QuestProgress> builder)
    {
        builder.ToTable("QuestProgresses");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.HasIndex(x => new { x.UserId, x.QuestId }).IsUnique();
        builder.HasOne(x => x.User).WithMany(x => x.QuestProgresses).HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Quest).WithMany(x => x.Progresses).HasForeignKey(x => x.QuestId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
