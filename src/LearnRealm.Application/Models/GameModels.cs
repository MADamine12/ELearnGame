using LearnRealm.Domain.Entities;
using LearnRealm.Domain.Enums;

namespace LearnRealm.Application.Models;

public sealed record XpPolicy
{
    public int BaseXpPerCorrectAnswer { get; init; } = 10;
    public decimal StreakBonusPerAnswer { get; init; } = 0.05m;
    public decimal MaximumStreakBonus { get; init; } = 0.5m;
}

public sealed record HeartState(int Hearts, DateTime? LastRegeneratedAtUtc);
public sealed record HeartLossResult(HeartState State, bool HeartLost);

public sealed record StreakState(
    int CurrentDays,
    int BestDays,
    DateOnly? LastQuestCompletionDate,
    int StreakFreezesAvailable);

public sealed record AdaptiveDifficultyState(
    DifficultyLevel Difficulty,
    int ConsecutiveCorrectAnswers = 0,
    int ConsecutiveWrongAnswers = 0);

public sealed record BossBattleState(
    int BossHealthRemaining,
    int DamagePerCorrectAnswer,
    DateTime DeadlineUtc,
    bool IsCompleted = false,
    bool IsFailed = false);

public sealed record BossAnswerResult(
    BossBattleState State,
    bool AnswerAccepted,
    bool BossDefeated,
    bool RareRewardDropped);

public sealed record QuestionAnswerSubmission(Guid? SelectedAnswerOptionId, string? Answer);
public sealed record AnswerValidationResult(bool IsCorrect);

public sealed record QuestionAttemptContext(
    Question Question,
    Guid QuestionSessionId,
    DateTime ServerStartedAtUtc,
    HeartState Hearts,
    int ConsecutiveCorrectAnswers,
    int CurrentReviewIntervalDays,
    bool IsReviewDue,
    int AttemptsInCurrentMinute,
    AdaptiveDifficultyState AdaptiveDifficulty);

public sealed record QuestionStartResponse(
    Guid SessionId,
    Guid QuestionId,
    string Prompt,
    QuestionType Type,
    DifficultyLevel Difficulty,
    int TimeLimitSeconds,
    IReadOnlyList<AnswerOptionForStudent> Options,
    DateTime ExpiresAtUtc);

public sealed record SubmitQuestionAnswerCommand(
    Guid UserId,
    Guid QuestionId,
    Guid SessionId,
    QuestionAnswerSubmission Answer);

public enum AttemptSubmissionStatus
{
    Accepted,
    QuestionUnavailable,
    OutOfHearts,
    RejectedByAntiCheat,
    StateChanged
}

public sealed record AttemptSubmissionResult(
    AttemptSubmissionStatus Status,
    bool? IsCorrect = null,
    int ExperienceAwarded = 0,
    HeartState? Hearts = null,
    DifficultyLevel? NextDifficulty = null,
    DateTime? ReviewDueAtUtc = null,
    AntiCheatFailure? AntiCheatFailure = null);

public enum AntiCheatFailure
{
    None,
    InvalidTimestamp,
    AnswerTooFast,
    TimeLimitExceeded,
    RateLimitExceeded
}

public sealed record AntiCheatResult(bool IsAllowed, AntiCheatFailure Failure);

public enum ShopPurchaseStatus
{
    Purchased,
    ItemUnavailable,
    InsufficientCoins,
    PriceChanged
}

public sealed record ShopPurchaseResult(
    ShopPurchaseStatus Status,
    Guid? ItemId = null,
    int? RemainingCoins = null,
    int Quantity = 0);

public sealed record AchievementStats(
    int CompletedQuestCount,
    int CurrentStreakDays,
    int CorrectAnswerCount,
    int PerfectBossQuestCount);

public sealed record LeaderboardCandidate(Guid UserId, string DisplayName, int ExperiencePoints, DateTime UpdatedAtUtc);
public sealed record LeaderboardRow(Guid UserId, string DisplayName, int ExperiencePoints, int Rank);
public sealed record LeaderboardQuery(
    LeaderboardPeriod Period,
    DateOnly PeriodStartDate,
    Guid? ClassId = null,
    IReadOnlyCollection<Guid>? FriendUserIds = null,
    int Limit = 50,
    Guid? ViewerUserId = null,
    bool FriendsOnly = false);

public sealed record EarnedAchievementSummary(
    Guid Id,
    string Name,
    string Description,
    string? IconUrl,
    DateTime EarnedAtUtc);

public sealed record DailyExperienceSummary(DateOnly Date, int ExperiencePoints);

public sealed record PlayerProgressSummary(
    Guid UserId,
    string UserName,
    string DisplayName,
    UserRole Role,
    string? AvatarUrl,
    int TotalExperiencePoints,
    int Level,
    long ExperienceIntoLevel,
    long ExperienceToNextLevel,
    int Coins,
    int Hearts,
    int MaximumHearts,
    DateTime? NextHeartAtUtc,
    int CurrentStreakDays,
    int BestStreakDays,
    int StreakFreezesAvailable,
    int CompletedQuestCount,
    int CorrectAnswerCount,
    int TodayCompletedQuestCount,
    int DailyQuestGoal,
    IReadOnlyList<EarnedAchievementSummary> Achievements,
    IReadOnlyList<DailyExperienceSummary> RecentExperience);

public sealed record DuelScorePolicy
{
    public int BaseCorrectAnswerPoints { get; init; } = 1000;
    public int MaximumSpeedBonusPoints { get; init; } = 500;
    public int MaximumSpeedBonusWindowMilliseconds { get; init; } = 10_000;
}

public sealed record DuelQuestionForClient(
    int RoundNumber,
    Guid QuestionId,
    string Prompt,
    QuestionType Type,
    int TimeLimitSeconds,
    DateTime DeadlineAtUtc,
    IReadOnlyList<AnswerOptionForStudent> Options);

public sealed record DuelJoinResult(
    DuelSummary Duel,
    bool StartedNow,
    DuelQuestionForClient? CurrentQuestion);

public sealed record DuelAnswerResult(
    Guid DuelId,
    int RoundNumber,
    Guid AnsweringPlayerId,
    bool? IsCorrect,
    int PointsAwarded,
    int PlayerOneScore,
    int PlayerTwoScore,
    bool RoundCompleted,
    DuelStatus Status,
    Guid? WinnerId,
    DuelQuestionForClient? NextQuestion);

public sealed record QuestRewardResult(bool Awarded, int ExperiencePoints, int Coins, bool QuestExists = true);

public sealed record CertificateIssueData(
    User User,
    World World,
    IReadOnlyCollection<Guid> RequiredQuestIds,
    IReadOnlySet<Guid> CompletedQuestIds,
    Certificate? ExistingCertificate);

public enum CertificateIssueStatus
{
    Issued,
    AlreadyIssued,
    NotEligible
}

public sealed record CertificateIssueResult(CertificateIssueStatus Status, Certificate? Certificate);
public sealed record CertificateSaveResult(Certificate Certificate, bool Created);
