using LearnRealm.Application.Models;
using LearnRealm.Domain.Entities;
using LearnRealm.Domain.Enums;

namespace LearnRealm.Application.Abstractions;

public interface IXpService
{
    int CalculateCorrectAnswerXp(DifficultyLevel difficulty, int consecutiveCorrectAnswers);
    long GetXpForLevel(int level);
    int GetLevelForTotalXp(long experiencePoints);
}

public interface IHeartsService
{
    HeartState Regenerate(HeartState state, DateTime nowUtc);
    HeartLossResult LoseHeart(HeartState state, DateTime nowUtc);
    HeartState Refill(DateTime nowUtc);
}

public interface IStreakService
{
    StreakState CompleteQuest(StreakState state, DateOnly completionDate);
}

public interface IAdaptiveDifficultyService
{
    AdaptiveDifficultyState RecordAnswer(AdaptiveDifficultyState state, bool isCorrect);
}

public interface ISpacedRepetitionService
{
    int GetNextIntervalDays(int currentIntervalDays, bool answeredCorrectly);
    DateTime GetNextReviewAtUtc(DateTime answeredAtUtc, int currentIntervalDays, bool answeredCorrectly);
}

public interface IBossBattleService
{
    BossBattleState Start(int bossHealth, int damagePerCorrectAnswer, DateTime startedAtUtc, TimeSpan timeLimit);
    BossAnswerResult RecordAnswer(BossBattleState state, bool isCorrect, DateTime answeredAtUtc);
}

public interface IPowerUpService
{
    IReadOnlyList<Guid> ApplyFiftyFifty(Question question);
    int AddExtraTime(int currentTimeLimitSeconds, int extraSeconds);
    int ApplyDoubleXp(int experiencePoints, bool isActive);
    bool ShouldLoseHeart(bool answeredCorrectly, bool skipQuestionUsed);
}

public interface IAnswerValidationService
{
    AnswerValidationResult Validate(Question question, QuestionAnswerSubmission submission);
}

public interface IQuestionAttemptService
{
    Task<QuestionStartResponse?> StartAsync(
        Guid userId,
        Guid questionId,
        CancellationToken cancellationToken = default);
    Task<AttemptSubmissionResult> SubmitAsync(
        SubmitQuestionAnswerCommand command,
        CancellationToken cancellationToken = default);
}

public interface IAntiCheatService
{
    AntiCheatResult ValidateAttempt(
        DateTime serverStartedAtUtc,
        DateTime answeredAtUtc,
        DateTime serverNowUtc,
        int timeLimitSeconds,
        int attemptsInCurrentMinute);
}

public interface IAchievementService
{
    IReadOnlyList<Achievement> GetNewlyEarned(
        AchievementStats stats,
        IEnumerable<Achievement> achievements,
        IEnumerable<string> alreadyEarnedKeys);
}

public interface IShopService
{
    Task<ShopPurchaseResult> PurchaseAsync(Guid userId, Guid itemId, CancellationToken cancellationToken = default);
}

public interface ILeaderboardService
{
    IReadOnlyList<LeaderboardRow> Rank(IEnumerable<LeaderboardCandidate> candidates);
    Task<IReadOnlyList<LeaderboardRow>> GetAsync(
        LeaderboardQuery query,
        CancellationToken cancellationToken = default);
}

public interface IPlayerProgressService
{
    Task<PlayerProgressSummary?> GetAsync(Guid userId, CancellationToken cancellationToken = default);
}

public interface IDuelScoringService
{
    int CalculateScore(bool answeredCorrectly, int responseMilliseconds);
}

public interface IDuelRealtimeService
{
    Task<DuelJoinResult?> JoinAsync(Guid userId, Guid duelId, CancellationToken cancellationToken);
    Task<DuelAnswerResult?> SubmitAnswerAsync(
        Guid userId,
        Guid duelId,
        int roundNumber,
        QuestionAnswerSubmission answer,
        CancellationToken cancellationToken);
    Task<IReadOnlyList<DuelAnswerResult>> AdvanceExpiredRoundsAsync(CancellationToken cancellationToken);
}

public interface ILeaderboardUpdatePublisher
{
    Task PublishScoreChangedAsync(Guid userId, int totalExperiencePoints, CancellationToken cancellationToken);
}

public interface IQuestRewardService
{
    Task<QuestRewardResult> CompleteQuestAsync(Guid userId, Guid questId, CancellationToken cancellationToken = default);
}

public interface ICertificateEligibilityService
{
    bool IsWorldComplete(IReadOnlyCollection<Guid> requiredQuestIds, IReadOnlySet<Guid> completedQuestIds);
}

public interface ICertificateService
{
    Task<CertificateIssueResult> IssueAsync(
        Guid userId,
        Guid worldId,
        CancellationToken cancellationToken = default);
}

public interface ICertificatePdfGenerator
{
    Task<byte[]> GenerateAsync(
        Certificate certificate,
        User user,
        World world,
        CancellationToken cancellationToken);
}

public interface ICertificateRepository
{
    Task<CertificateIssueData?> GetIssueDataAsync(
        Guid userId,
        Guid worldId,
        CancellationToken cancellationToken);

    Task<CertificateSaveResult> SaveCertificateAndPdfAsync(
        Certificate certificate,
        byte[] pdf,
        CancellationToken cancellationToken);
}

public interface ILeaderboardRepository
{
    Task<IReadOnlyList<LeaderboardCandidate>> GetCandidatesAsync(
        LeaderboardQuery query,
        CancellationToken cancellationToken);
}

public interface IShopRepository
{
    Task<Item?> GetAvailableItemAsync(Guid itemId, CancellationToken cancellationToken);
    Task<ShopPurchaseResult> TryPurchaseAtomicallyAsync(
        Guid userId,
        Guid itemId,
        int expectedCoinPrice,
        CancellationToken cancellationToken);
}

public interface IQuestRewardRepository
{
    Task<Quest?> GetPublishedQuestAsync(Guid questId, CancellationToken cancellationToken);
    Task<bool> TryCompleteAndAwardAsync(
        Guid userId,
        Guid questId,
        int experiencePoints,
        int coins,
        CancellationToken cancellationToken);
}

public interface IQuestionAttemptRepository
{
    Task<QuestionStartResponse?> StartQuestionAsync(
        Guid userId,
        Guid questionId,
        CancellationToken cancellationToken);

    Task<QuestionAttemptContext?> GetContextAsync(
        Guid userId,
        Guid questionId,
        Guid sessionId,
        CancellationToken cancellationToken);

    Task<bool> RecordAtomicallyAsync(
        QuestionAttemptContext context,
        QuestionAttempt attempt,
        HeartState updatedHearts,
        int nextCorrectAnswerStreak,
        AdaptiveDifficultyState nextAdaptiveDifficulty,
        CancellationToken cancellationToken);
}
