using LearnRealm.Application.Abstractions;
using LearnRealm.Application.Models;
using LearnRealm.Domain.Entities;
using LearnRealm.Domain.Enums;
using LearnRealm.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LearnRealm.Infrastructure.Services;

public sealed class PlayerProgressService(
    LearnRealmDbContext dbContext,
    IXpService xpService,
    IHeartsService heartsService,
    TimeProvider timeProvider) : IPlayerProgressService
{
    public async Task<PlayerProgressSummary?> GetAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var user = await dbContext.GameUsers
            .Include(candidate => candidate.Profile)
            .SingleOrDefaultAsync(candidate => candidate.Id == userId && candidate.IsActive, cancellationToken);
        if (user is null)
        {
            return null;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var regeneratedHearts = heartsService.Regenerate(
            new HeartState(user.Hearts, user.HeartsLastRegeneratedAtUtc),
            now);
        if (regeneratedHearts != new HeartState(user.Hearts, user.HeartsLastRegeneratedAtUtc))
        {
            user.Hearts = regeneratedHearts.Hearts;
            user.HeartsLastRegeneratedAtUtc = regeneratedHearts.LastRegeneratedAtUtc;
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        var streak = await dbContext.Streaks
            .AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.UserId == userId, cancellationToken);
        var today = DateOnly.FromDateTime(now);
        var currentStreakDays = streak?.CurrentDays ?? 0;
        if (streak?.LastQuestCompletionDate is DateOnly lastCompletionDate &&
            lastCompletionDate < today.AddDays(-1))
        {
            currentStreakDays = 0;
        }

        var completedQuestCount = await dbContext.QuestProgresses.CountAsync(
            progress => progress.UserId == userId && progress.Status == QuestProgressStatus.Completed,
            cancellationToken);
        var correctAnswerCount = await dbContext.QuestionAttempts.CountAsync(
            attempt => attempt.UserId == userId && attempt.IsCorrect,
            cancellationToken);
        var todayStartUtc = DateTime.SpecifyKind(today.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
        var todayCompletedQuestCount = await dbContext.QuestProgresses.CountAsync(
            progress => progress.UserId == userId &&
                        progress.Status == QuestProgressStatus.Completed &&
                        progress.CompletedAtUtc >= todayStartUtc,
            cancellationToken);

        var historyStart = today.AddDays(-6);
        var historyStartUtc = DateTime.SpecifyKind(historyStart.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
        var experienceTransactions = await dbContext.Transactions
            .AsNoTracking()
            .Where(transaction => transaction.UserId == userId &&
                                  transaction.Currency == CurrencyType.ExperiencePoints &&
                                  transaction.CreatedAtUtc >= historyStartUtc)
            .Select(transaction => new { transaction.CreatedAtUtc, transaction.Amount })
            .ToListAsync(cancellationToken);
        var experienceByDate = experienceTransactions
            .GroupBy(transaction => DateOnly.FromDateTime(transaction.CreatedAtUtc))
            .ToDictionary(group => group.Key, group => group.Sum(transaction => transaction.Amount));
        var recentExperience = Enumerable.Range(0, 7)
            .Select(offset =>
            {
                var date = historyStart.AddDays(offset);
                return new DailyExperienceSummary(date, experienceByDate.GetValueOrDefault(date));
            })
            .ToArray();

        var achievements = await dbContext.UserAchievements
            .AsNoTracking()
            .Where(earned => earned.UserId == userId)
            .OrderByDescending(earned => earned.EarnedAtUtc)
            .Select(earned => new EarnedAchievementSummary(
                earned.AchievementId,
                earned.Achievement.Name,
                earned.Achievement.Description,
                earned.Achievement.IconUrl,
                earned.EarnedAtUtc))
            .ToListAsync(cancellationToken);

        var level = Math.Max(1, xpService.GetLevelForTotalXp(user.ExperiencePoints));
        var currentLevelThreshold = level == 1 ? 0 : xpService.GetXpForLevel(level);
        var nextLevelThreshold = xpService.GetXpForLevel(checked(level + 1));
        var displayName = user.Profile?.DisplayName;
        return new PlayerProgressSummary(
            user.Id,
            user.UserName,
            string.IsNullOrWhiteSpace(displayName) ? user.UserName : displayName,
            user.Role,
            user.Profile?.AvatarUrl,
            user.ExperiencePoints,
            level,
            Math.Max(0, user.ExperiencePoints - currentLevelThreshold),
            Math.Max(1, nextLevelThreshold - currentLevelThreshold),
            user.Coins,
            user.Hearts,
            LearnRealm.Application.Services.HeartsService.MaximumHearts,
            user.HeartsLastRegeneratedAtUtc,
            currentStreakDays,
            streak?.BestDays ?? 0,
            streak?.StreakFreezesAvailable ?? 0,
            completedQuestCount,
            correctAnswerCount,
            todayCompletedQuestCount,
            1,
            achievements,
            recentExperience);
    }
}
