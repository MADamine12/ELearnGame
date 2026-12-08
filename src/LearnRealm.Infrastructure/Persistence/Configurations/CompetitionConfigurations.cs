using LearnRealm.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LearnRealm.Infrastructure.Persistence.Configurations;

internal sealed class DuelConfiguration : IEntityTypeConfiguration<Duel>
{
    public void Configure(EntityTypeBuilder<Duel> builder)
    {
        builder.ToTable("Duels");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.PlayerOneId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.PlayerTwoId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.WinnerId).OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(t => t.HasCheckConstraint("CK_Duels_DifferentPlayers", "[PlayerOneId] <> [PlayerTwoId]"));
    }
}

internal sealed class DuelRoundConfiguration : IEntityTypeConfiguration<DuelRound>
{
    public void Configure(EntityTypeBuilder<DuelRound> builder)
    {
        builder.ToTable("DuelRounds");
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.DuelId, x.RoundNumber }).IsUnique();
        builder.HasIndex(x => x.DeadlineAtUtc);
        builder.HasOne(x => x.Duel).WithMany(x => x.Rounds).HasForeignKey(x => x.DuelId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Question).WithMany().HasForeignKey(x => x.QuestionId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.ToTable(t => t.HasCheckConstraint("CK_DuelRounds_RoundNumber", "[RoundNumber] > 0"));
        builder.ToTable(t => t.HasCheckConstraint(
            "CK_DuelRounds_ResponseTimes",
            "([PlayerOneResponseMilliseconds] IS NULL OR [PlayerOneResponseMilliseconds] >= 0) AND " +
            "([PlayerTwoResponseMilliseconds] IS NULL OR [PlayerTwoResponseMilliseconds] >= 0)"));
    }
}

internal sealed class LeaderboardEntryConfiguration : IEntityTypeConfiguration<LeaderboardEntry>
{
    public void Configure(EntityTypeBuilder<LeaderboardEntry> builder)
    {
        builder.ToTable("LeaderboardEntries");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Period).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.HasIndex(x => new { x.UserId, x.ClassId, x.Period, x.PeriodStartDate });
        builder.HasIndex(x => new { x.ClassId, x.Period, x.PeriodStartDate, x.Rank });
        builder.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.Class).WithMany(x => x.LeaderboardEntries).HasForeignKey(x => x.ClassId)
            .OnDelete(DeleteBehavior.SetNull);
        builder.ToTable(t => t.HasCheckConstraint("CK_LeaderboardEntries_Rank", "[Rank] > 0"));
    }
}

internal sealed class EnrollmentConfiguration : IEntityTypeConfiguration<Enrollment>
{
    public void Configure(EntityTypeBuilder<Enrollment> builder)
    {
        builder.ToTable("Enrollments");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Role).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.HasIndex(x => new { x.ClassId, x.UserId }).IsUnique();
        builder.HasOne(x => x.Class).WithMany(x => x.Enrollments).HasForeignKey(x => x.ClassId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(x => x.User).WithMany(x => x.Enrollments).HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class CertificateConfiguration : IEntityTypeConfiguration<Certificate>
{
    public void Configure(EntityTypeBuilder<Certificate> builder)
    {
        builder.ToTable("Certificates");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.CertificateNumber).HasMaxLength(100).IsRequired();
        builder.Property(x => x.DocumentUrl).HasMaxLength(2048);
        builder.HasIndex(x => x.CertificateNumber).IsUnique();
        builder.HasIndex(x => new { x.UserId, x.WorldId }).IsUnique();
        builder.HasOne(x => x.User).WithMany(x => x.Certificates).HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<World>().WithMany().HasForeignKey(x => x.WorldId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.Quest).WithMany(x => x.Certificates).HasForeignKey(x => x.QuestId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
