using System.Data;
using LearnRealm.Application.Abstractions;
using LearnRealm.Application.Models;
using LearnRealm.Domain.Entities;
using LearnRealm.Domain.Enums;
using LearnRealm.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using GameTransaction = LearnRealm.Domain.Entities.Transaction;

namespace LearnRealm.Infrastructure.Persistence;

public sealed class ShopRepository(LearnRealmDbContext dbContext) : IShopRepository
{
    public Task<Item?> GetAvailableItemAsync(Guid itemId, CancellationToken cancellationToken) =>
        dbContext.Items.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == itemId && item.IsAvailable, cancellationToken);

    public async Task<ShopPurchaseResult> TryPurchaseAtomicallyAsync(
        Guid userId,
        Guid itemId,
        int expectedCoinPrice,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);
        var item = await dbContext.Items.SingleOrDefaultAsync(
            candidate => candidate.Id == itemId && candidate.IsAvailable,
            cancellationToken);
        if (item is null)
        {
            return new ShopPurchaseResult(ShopPurchaseStatus.ItemUnavailable, itemId);
        }

        if (item.CoinPrice != expectedCoinPrice)
        {
            return new ShopPurchaseResult(ShopPurchaseStatus.PriceChanged, itemId);
        }

        var user = await dbContext.GameUsers.SingleOrDefaultAsync(candidate => candidate.Id == userId, cancellationToken);
        if (user is null || user.Coins < item.CoinPrice)
        {
            return new ShopPurchaseResult(ShopPurchaseStatus.InsufficientCoins, itemId, user?.Coins);
        }

        var inventoryItem = await dbContext.Inventories.SingleOrDefaultAsync(
            entry => entry.UserId == userId && entry.ItemId == itemId,
            cancellationToken);
        if (inventoryItem is null)
        {
            dbContext.Inventories.Add(new Inventory
            {
                UserId = userId,
                ItemId = itemId,
                Quantity = 1
            });
        }
        else
        {
            inventoryItem.Quantity = checked(inventoryItem.Quantity + 1);
        }

        user.Coins -= item.CoinPrice;
        if (item.CoinPrice != 0)
        {
            dbContext.Transactions.Add(new GameTransaction
            {
                UserId = userId,
                ItemId = itemId,
                Type = TransactionType.Purchase,
                Currency = CurrencyType.Coins,
                Amount = -item.CoinPrice,
                Description = $"Purchased {item.Name}"
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new ShopPurchaseResult(ShopPurchaseStatus.Purchased, itemId, user.Coins, 1);
    }
}

public sealed class QuestRewardRepository(
    LearnRealmDbContext dbContext,
    IStreakService streakService,
    TimeProvider timeProvider,
    ILeaderboardUpdatePublisher leaderboardUpdates) : IQuestRewardRepository
{
    public Task<Quest?> GetPublishedQuestAsync(Guid questId, CancellationToken cancellationToken) =>
        dbContext.Quests.AsNoTracking()
            .SingleOrDefaultAsync(
                quest => quest.Id == questId && quest.IsPublished && quest.World.IsPublished,
                cancellationToken);

    public async Task<bool> TryCompleteAndAwardAsync(
        Guid userId,
        Guid questId,
        int experiencePoints,
        int coins,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);
        var quest = await dbContext.Quests
            .Include(candidate => candidate.Questions)
            .Where(candidate => candidate.Id == questId && candidate.IsPublished && candidate.World.IsPublished)
            .SingleOrDefaultAsync(cancellationToken);
        var user = await dbContext.GameUsers.SingleOrDefaultAsync(candidate => candidate.Id == userId, cancellationToken);
        if (quest is null || user is null || !user.IsActive || quest.Questions.Count == 0)
        {
            return false;
        }

        var requiredQuestionIds = quest.Questions
            .Where(question => question.IsPublished)
            .Select(question => question.Id)
            .ToArray();
        var questionResults = await dbContext.QuestionAttempts
            .Where(attempt => attempt.UserId == userId &&
                              requiredQuestionIds.Contains(attempt.QuestionId))
            .OrderByDescending(attempt => attempt.AnsweredAtUtc)
            .ThenByDescending(attempt => attempt.Id)
            .Select(attempt => new { attempt.QuestionId, attempt.IsCorrect })
            .ToListAsync(cancellationToken);
        var latestResultByQuestion = questionResults
            .GroupBy(attempt => attempt.QuestionId)
            .ToDictionary(group => group.Key, group => group.First().IsCorrect);
        if (requiredQuestionIds.Length == 0 ||
            requiredQuestionIds.Any(questionId =>
                !latestResultByQuestion.TryGetValue(questionId, out var latestCorrect) || !latestCorrect))
        {
            return false;
        }

        var progress = await dbContext.QuestProgresses
            .SingleOrDefaultAsync(entry => entry.UserId == userId && entry.QuestId == questId, cancellationToken);
        if (progress?.Status == QuestProgressStatus.Completed)
        {
            return false;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        if (progress is null)
        {
            progress = new QuestProgress
            {
                UserId = userId,
                QuestId = questId,
                StartedAtUtc = now
            };
            dbContext.QuestProgresses.Add(progress);
        }

        progress.Status = QuestProgressStatus.Completed;
        progress.TotalQuestions = requiredQuestionIds.Length;
        progress.CorrectAnswers = requiredQuestionIds.Length;
        progress.ExperienceAwarded = experiencePoints;
        progress.CompletedAtUtc = now;
        user.ExperiencePoints = checked(user.ExperiencePoints + experiencePoints);
        user.Coins = checked(user.Coins + coins);

        var streak = await dbContext.Streaks.SingleOrDefaultAsync(entry => entry.UserId == userId, cancellationToken);
        if (streak is null)
        {
            streak = new Streak { UserId = userId };
            dbContext.Streaks.Add(streak);
        }

        var updatedStreak = streakService.CompleteQuest(
            new StreakState(streak.CurrentDays, streak.BestDays, streak.LastQuestCompletionDate, streak.StreakFreezesAvailable),
            DateOnly.FromDateTime(now));
        streak.CurrentDays = updatedStreak.CurrentDays;
        streak.BestDays = updatedStreak.BestDays;
        streak.LastQuestCompletionDate = updatedStreak.LastQuestCompletionDate;
        streak.StreakFreezesAvailable = updatedStreak.StreakFreezesAvailable;

        if (experiencePoints > 0)
        {
            dbContext.Transactions.Add(new GameTransaction
            {
                UserId = userId,
                Type = TransactionType.QuestReward,
                Currency = CurrencyType.ExperiencePoints,
                Amount = experiencePoints,
                Description = $"Quest reward: {quest.Name}"
            });
        }

        if (coins > 0)
        {
            dbContext.Transactions.Add(new GameTransaction
            {
                UserId = userId,
                Type = TransactionType.QuestReward,
                Currency = CurrencyType.Coins,
                Amount = coins,
                Description = $"Quest reward: {quest.Name}"
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        if (experiencePoints > 0)
        {
            await leaderboardUpdates.PublishScoreChangedAsync(userId, user.ExperiencePoints, CancellationToken.None);
        }

        return true;
    }
}

public sealed class QuestionAttemptRepository(
    LearnRealmDbContext dbContext,
    TimeProvider timeProvider,
    IXpService xpService,
    ILeaderboardUpdatePublisher leaderboardUpdates) : IQuestionAttemptRepository
{
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromMinutes(5);

    public async Task<QuestionStartResponse?> StartQuestionAsync(
        Guid userId,
        Guid questionId,
        CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var question = await dbContext.Questions
            .AsNoTracking()
            .Include(candidate => candidate.AnswerOptions)
            .Include(candidate => candidate.Quest)
                .ThenInclude(quest => quest.World)
            .Where(candidate => candidate.Id == questionId &&
                                candidate.IsPublished &&
                                candidate.Quest.IsPublished &&
                                candidate.Quest.World.IsPublished)
            .SingleOrDefaultAsync(cancellationToken);
        var user = await dbContext.GameUsers
            .AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.Id == userId && candidate.IsActive, cancellationToken);
        if (question is null || user is null)
        {
            return null;
        }

        var userLevel = xpService.GetLevelForTotalXp(user.ExperiencePoints);
        if (question.Quest.RequiredLevel > userLevel ||
            !await dbContext.Quests
                .Where(previous => previous.WorldId == question.Quest.WorldId &&
                                   previous.IsPublished &&
                                   previous.SortOrder < question.Quest.SortOrder)
                .AllAsync(previous => previous.Progresses.Any(progress =>
                    progress.UserId == userId && progress.Status == QuestProgressStatus.Completed),
                    cancellationToken))
        {
            return null;
        }

        var latestAttempt = await dbContext.QuestionAttempts
            .Where(attempt => attempt.UserId == userId && attempt.QuestionId == questionId)
            .OrderByDescending(attempt => attempt.AnsweredAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
        if (latestAttempt is { IsCorrect: true } &&
            (latestAttempt.ReviewDueAtUtc is null || latestAttempt.ReviewDueAtUtc > now))
        {
            return null;
        }

        if (latestAttempt?.ReviewDueAtUtc is DateTime reviewDueAt && reviewDueAt > now)
        {
            return null;
        }

        var session = new QuestionSession
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            QuestionId = questionId,
            StartedAtUtc = now,
            ExpiresAtUtc = now.AddSeconds(Math.Max(SessionLifetime.TotalSeconds, question.TimeLimitSeconds + 5d))
        };
        dbContext.QuestionSessions.Add(session);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new QuestionStartResponse(
            session.Id,
            question.Id,
            question.Prompt,
            question.Type,
            question.Difficulty,
            question.TimeLimitSeconds,
            question.AnswerOptions
                .OrderBy(option => option.SortOrder)
                .Select(option => new AnswerOptionForStudent(option.Id, option.Text, option.SortOrder))
                .ToArray(),
            session.ExpiresAtUtc);
    }

    public async Task<QuestionAttemptContext?> GetContextAsync(
        Guid userId,
        Guid questionId,
        Guid sessionId,
        CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var session = await dbContext.QuestionSessions
            .AsNoTracking()
            .SingleOrDefaultAsync(candidate =>
                candidate.Id == sessionId &&
                candidate.UserId == userId &&
                candidate.QuestionId == questionId &&
                candidate.ConsumedAtUtc == null &&
                candidate.ExpiresAtUtc > now,
                cancellationToken);
        if (session is null)
        {
            return null;
        }

        var question = await dbContext.Questions
            .AsNoTracking()
            .Include(candidate => candidate.AnswerOptions)
            .Include(candidate => candidate.Quest)
                .ThenInclude(quest => quest.World)
            .SingleOrDefaultAsync(candidate =>
                candidate.Id == questionId && candidate.IsPublished && candidate.Quest.IsPublished,
                cancellationToken);
        var user = await dbContext.GameUsers.AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.Id == userId, cancellationToken);
        if (question is null || !question.Quest.World.IsPublished || user is null || !user.IsActive)
        {
            return null;
        }

        var latestAttempt = await dbContext.QuestionAttempts
            .Where(attempt => attempt.UserId == userId && attempt.QuestionId == questionId)
            .OrderByDescending(attempt => attempt.AnsweredAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
        if (latestAttempt?.ReviewDueAtUtc is DateTime reviewDueAt && reviewDueAt > now)
        {
            return null;
        }
        var recentAttemptCount = await dbContext.QuestionAttempts
            .CountAsync(attempt => attempt.UserId == userId && attempt.AnsweredAtUtc >= now.AddMinutes(-1), cancellationToken);
        return new QuestionAttemptContext(
            question,
            session.Id,
            session.StartedAtUtc,
            new HeartState(user.Hearts, user.HeartsLastRegeneratedAtUtc),
            user.ConsecutiveCorrectAnswers,
            latestAttempt?.ReviewIntervalDays ?? 0,
            latestAttempt?.ReviewDueAtUtc is DateTime dueAt && dueAt <= now,
            recentAttemptCount,
            new AdaptiveDifficultyState(
                user.CurrentDifficulty,
                user.AdaptiveConsecutiveCorrectAnswers,
                user.ConsecutiveWrongAnswers));
    }

    public async Task<bool> RecordAtomicallyAsync(
        QuestionAttemptContext context,
        QuestionAttempt attempt,
        HeartState updatedHearts,
        int nextCorrectAnswerStreak,
        AdaptiveDifficultyState nextAdaptiveDifficulty,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);
        var session = await dbContext.QuestionSessions.SingleOrDefaultAsync(candidate =>
            candidate.Id == context.QuestionSessionId &&
            candidate.UserId == attempt.UserId &&
            candidate.QuestionId == attempt.QuestionId &&
            candidate.ConsumedAtUtc == null,
            cancellationToken);
        var user = await dbContext.GameUsers.SingleOrDefaultAsync(candidate => candidate.Id == attempt.UserId, cancellationToken);
        if (session is null ||
            user is null ||
            session.ExpiresAtUtc <= attempt.AnsweredAtUtc ||
            user.Hearts != context.Hearts.Hearts ||
            user.ConsecutiveCorrectAnswers != context.ConsecutiveCorrectAnswers ||
            user.CurrentDifficulty != context.AdaptiveDifficulty.Difficulty ||
            user.AdaptiveConsecutiveCorrectAnswers != context.AdaptiveDifficulty.ConsecutiveCorrectAnswers ||
            user.ConsecutiveWrongAnswers != context.AdaptiveDifficulty.ConsecutiveWrongAnswers)
        {
            return false;
        }

        session.ConsumedAtUtc = attempt.AnsweredAtUtc;
        user.Hearts = updatedHearts.Hearts;
        user.HeartsLastRegeneratedAtUtc = updatedHearts.LastRegeneratedAtUtc;
        user.ExperiencePoints = checked(user.ExperiencePoints + attempt.ExperienceAwarded);
        user.ConsecutiveCorrectAnswers = nextCorrectAnswerStreak;
        user.AdaptiveConsecutiveCorrectAnswers = nextAdaptiveDifficulty.ConsecutiveCorrectAnswers;
        user.ConsecutiveWrongAnswers = nextAdaptiveDifficulty.ConsecutiveWrongAnswers;
        user.CurrentDifficulty = nextAdaptiveDifficulty.Difficulty;
        attempt.CreatedAtUtc = attempt.AnsweredAtUtc;
        dbContext.QuestionAttempts.Add(attempt);

        if (attempt.ExperienceAwarded > 0)
        {
            dbContext.Transactions.Add(new GameTransaction
            {
                UserId = attempt.UserId,
                Type = TransactionType.QuestionReward,
                Currency = CurrencyType.ExperiencePoints,
                Amount = attempt.ExperienceAwarded,
                Description = "Correct question answer"
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        if (attempt.ExperienceAwarded > 0)
        {
            await leaderboardUpdates.PublishScoreChangedAsync(
                attempt.UserId,
                user.ExperiencePoints,
                CancellationToken.None);
        }

        return true;
    }
}

public sealed class LeaderboardRepository(LearnRealmDbContext dbContext) : ILeaderboardRepository
{
    public async Task<IReadOnlyList<LeaderboardCandidate>> GetCandidatesAsync(
        LeaderboardQuery query,
        CancellationToken cancellationToken)
    {
        var users = dbContext.GameUsers.AsNoTracking().Where(user => user.IsActive);
        if (query.ClassId is Guid classId)
        {
            var classUserIds = dbContext.Enrollments
                .Where(enrollment => enrollment.ClassId == classId &&
                                     enrollment.Role == EnrollmentRole.Student)
                .Select(enrollment => enrollment.UserId);
            users = users.Where(user => classUserIds.Contains(user.Id));
        }

        if (query.FriendsOnly)
        {
            if (query.ViewerUserId is not Guid viewerId)
            {
                return [];
            }

            var duelFriendIds = dbContext.Duels
                .Where(duel => duel.PlayerOneId == viewerId || duel.PlayerTwoId == viewerId)
                .Select(duel => duel.PlayerOneId == viewerId ? duel.PlayerTwoId : duel.PlayerOneId)
                .Distinct();
            users = users.Where(user => user.Id == viewerId || duelFriendIds.Contains(user.Id));
        }

        IQueryable<LeaderboardCandidate> candidates;
        if (query.Period == LeaderboardPeriod.Weekly)
        {
            var start = DateTime.SpecifyKind(
                query.PeriodStartDate.ToDateTime(TimeOnly.MinValue),
                DateTimeKind.Utc);
            candidates = users.Select(user => new LeaderboardCandidate(
                user.Id,
                user.Profile == null || user.Profile.DisplayName == ""
                    ? user.UserName
                    : user.Profile.DisplayName,
                dbContext.Transactions
                    .Where(entry => entry.UserId == user.Id &&
                                    entry.Currency == CurrencyType.ExperiencePoints &&
                                    entry.CreatedAtUtc >= start)
                    .Sum(entry => (int?)entry.Amount) ?? 0,
                user.UpdatedAtUtc ?? user.CreatedAtUtc));
        }
        else if (query.Period == LeaderboardPeriod.AllTime)
        {
            candidates = users.Select(user => new LeaderboardCandidate(
                user.Id,
                user.Profile == null || user.Profile.DisplayName == ""
                    ? user.UserName
                    : user.Profile.DisplayName,
                user.ExperiencePoints,
                user.UpdatedAtUtc ?? user.CreatedAtUtc));
        }
        else
        {
            throw new ArgumentOutOfRangeException(nameof(query), "Unsupported leaderboard period.");
        }

        return await candidates
            .OrderByDescending(candidate => candidate.ExperiencePoints)
            .ThenBy(candidate => candidate.UserId)
            .Take(query.Limit)
            .ToListAsync(cancellationToken);
    }
}
