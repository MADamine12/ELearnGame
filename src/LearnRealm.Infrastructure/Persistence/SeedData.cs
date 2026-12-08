using LearnRealm.Domain.Entities;
using LearnRealm.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace LearnRealm.Infrastructure.Persistence;

internal static class SeedData
{
    private static readonly DateTime SeededAtUtc = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public static void Configure(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Item>().HasData(
            new Item
            {
                Id = Guid.Parse("10000000-0000-0000-0000-000000000001"),
                Name = "Streak Freeze",
                Description = "Protects your daily streak for one missed day.",
                Type = ItemType.StreakFreeze,
                CoinPrice = 120,
                IsAvailable = true,
                CreatedAtUtc = SeededAtUtc
            },
            new Item
            {
                Id = Guid.Parse("10000000-0000-0000-0000-000000000002"),
                Name = "Heart Refill",
                Description = "Restores hearts to the maximum.",
                Type = ItemType.HeartRefill,
                CoinPrice = 80,
                IsAvailable = true,
                CreatedAtUtc = SeededAtUtc
            },
            new Item
            {
                Id = Guid.Parse("10000000-0000-0000-0000-000000000003"),
                Name = "Fifty-Fifty",
                Description = "Removes two incorrect choices from a multiple-choice question.",
                Type = ItemType.FiftyFifty,
                CoinPrice = 35,
                IsAvailable = true,
                CreatedAtUtc = SeededAtUtc
            },
            new Item
            {
                Id = Guid.Parse("10000000-0000-0000-0000-000000000004"),
                Name = "Skip Question",
                Description = "Skips one question without losing a heart.",
                Type = ItemType.SkipQuestion,
                CoinPrice = 50,
                IsAvailable = true,
                CreatedAtUtc = SeededAtUtc
            },
            new Item
            {
                Id = Guid.Parse("10000000-0000-0000-0000-000000000005"),
                Name = "Extra Time",
                Description = "Adds time to the current timed question.",
                Type = ItemType.ExtraTime,
                CoinPrice = 30,
                IsAvailable = true,
                CreatedAtUtc = SeededAtUtc
            },
            new Item
            {
                Id = Guid.Parse("10000000-0000-0000-0000-000000000006"),
                Name = "Double XP",
                Description = "Doubles experience earned for one quest.",
                Type = ItemType.DoubleXp,
                CoinPrice = 100,
                IsAvailable = true,
                CreatedAtUtc = SeededAtUtc
            });

        modelBuilder.Entity<Achievement>().HasData(
            new Achievement
            {
                Id = Guid.Parse("20000000-0000-0000-0000-000000000001"),
                Key = "first-quest",
                Name = "First Steps",
                Description = "Complete your first quest.",
                Rule = "CompletedQuestCount >= 1",
                ExperienceReward = 25,
                CreatedAtUtc = SeededAtUtc
            },
            new Achievement
            {
                Id = Guid.Parse("20000000-0000-0000-0000-000000000002"),
                Key = "seven-day-streak",
                Name = "Week of Wonder",
                Description = "Maintain a seven-day learning streak.",
                Rule = "CurrentStreakDays >= 7",
                ExperienceReward = 100,
                CreatedAtUtc = SeededAtUtc
            },
            new Achievement
            {
                Id = Guid.Parse("20000000-0000-0000-0000-000000000003"),
                Key = "hundred-correct",
                Name = "Knowledge Seeker",
                Description = "Answer 100 questions correctly.",
                Rule = "CorrectAnswerCount >= 100",
                ExperienceReward = 150,
                CreatedAtUtc = SeededAtUtc
            },
            new Achievement
            {
                Id = Guid.Parse("20000000-0000-0000-0000-000000000004"),
                Key = "perfect-boss",
                Name = "Untouched Champion",
                Description = "Complete a boss quest without a wrong answer.",
                Rule = "PerfectBossQuestCount >= 1",
                ExperienceReward = 200,
                CreatedAtUtc = SeededAtUtc
            });
    }
}
