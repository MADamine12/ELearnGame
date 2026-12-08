using LearnRealm.Domain.Entities;
using LearnRealm.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace LearnRealm.Infrastructure.Persistence;

public sealed class LearnRealmDbContext(DbContextOptions<LearnRealmDbContext> options)
    : IdentityDbContext<ApplicationIdentityUser, IdentityRole<Guid>, Guid>(options)
{
    public DbSet<User> GameUsers => Set<User>();
    public DbSet<Profile> Profiles => Set<Profile>();
    public DbSet<World> Worlds => Set<World>();
    public DbSet<Quest> Quests => Set<Quest>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<AnswerOption> AnswerOptions => Set<AnswerOption>();
    public DbSet<QuestionAttempt> QuestionAttempts => Set<QuestionAttempt>();
    public DbSet<QuestionSession> QuestionSessions => Set<QuestionSession>();
    public DbSet<QuestProgress> QuestProgresses => Set<QuestProgress>();
    public DbSet<Streak> Streaks => Set<Streak>();
    public DbSet<Achievement> Achievements => Set<Achievement>();
    public DbSet<UserAchievement> UserAchievements => Set<UserAchievement>();
    public DbSet<Item> Items => Set<Item>();
    public DbSet<Inventory> Inventories => Set<Inventory>();
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<Duel> Duels => Set<Duel>();
    public DbSet<DuelRound> DuelRounds => Set<DuelRound>();
    public DbSet<LeaderboardEntry> LeaderboardEntries => Set<LeaderboardEntry>();
    public DbSet<Class> Classes => Set<Class>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();
    public DbSet<Certificate> Certificates => Set<Certificate>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(LearnRealmDbContext).Assembly);
        modelBuilder.Entity<ApplicationIdentityUser>()
            .HasOne<User>()
            .WithOne()
            .HasForeignKey<ApplicationIdentityUser>(x => x.Id)
            .OnDelete(DeleteBehavior.Cascade);
        SeedData.Configure(modelBuilder);
    }
}
