using LearnRealm.Domain.Enums;

namespace LearnRealm.Application.Models;

public sealed record RegisterUserCommand(string UserName, string Email, string Password);
public sealed record LoginCommand(string Email, string Password);
public sealed record AuthResponse(Guid UserId, string UserName, UserRole Role, string AccessToken, DateTime ExpiresAtUtc);

public sealed record WorldSummary(Guid Id, string Name, string Slug, string Description, SubjectType Subject, bool IsUnlocked);
public sealed record QuestSummary(Guid Id, string Name, string Description, int SortOrder, DifficultyLevel Difficulty, bool IsUnlocked);
public sealed record QuestionForStudent(Guid Id, string Prompt, QuestionType Type, DifficultyLevel Difficulty, int TimeLimitSeconds,
    IReadOnlyList<AnswerOptionForStudent> Options);
public sealed record AnswerOptionForStudent(Guid Id, string Text, int SortOrder);
public sealed record QuestDetail(Guid Id, string Name, string Description, bool IsBossQuest, int? BossHealth,
    int? TimeLimitSeconds, int ExperienceReward, int CoinReward, IReadOnlyList<QuestionForStudent> Questions,
    int TotalQuestionCount, DateTime? NextReviewAtUtc, bool IsCompleted, bool CanComplete);

public sealed record ShopItemSummary(Guid Id, string Name, string Description, ItemType Type, int CoinPrice, string? AssetUrl);
public sealed record InventoryEntrySummary(Guid ItemId, string Name, ItemType Type, int Quantity, DateTime? ExpiresAtUtc);

public sealed record DuelCreateCommand(Guid OpponentUserId);
public sealed record DuelSummary(Guid Id, Guid PlayerOneId, Guid PlayerTwoId, DuelStatus Status, int RoundCount);

public sealed record CreateWorldCommand(string Name, string Slug, string Description, SubjectType Subject);
public sealed record CreateQuestCommand(string Name, string Description, int SortOrder, int RequiredLevel,
    int ExperienceReward, int CoinReward, DifficultyLevel Difficulty, bool IsBossQuest, int? BossHealth, int? TimeLimitSeconds);
public sealed record CreateQuestionCommand(string Prompt, QuestionType Type, DifficultyLevel Difficulty,
    string? Explanation, string? CorrectAnswer, int TimeLimitSeconds, IReadOnlyList<CreateAnswerOptionCommand> Options);
public sealed record CreateAnswerOptionCommand(string Text, bool IsCorrect, int SortOrder);
public sealed record PredictDifficultyCommand(string Prompt, QuestionType Type, IReadOnlyList<string>? Options);
public sealed record CreateWorldQuestionCommand(string Prompt, QuestionType Type,
    string? Explanation, string? CorrectAnswer, int TimeLimitSeconds, IReadOnlyList<CreateAnswerOptionCommand> Options);
public sealed record WorldQuestionCreated(Guid QuestionId, Guid QuestId, DifficultyLevel Difficulty, int QuestionXp,
    DifficultyLevel QuestDifficulty, int QuestXp, string Reasoning);
public sealed record DifficultyPrediction(DifficultyLevel Difficulty, int SuggestedXp, string Reasoning);
public sealed record ClassAnalytics(Guid ClassId, int EnrolledStudents, int CompletedQuests, decimal AverageAccuracy);

public sealed record AdminUserSummary(Guid Id, string UserName, string Email, UserRole Role, bool IsActive);
public sealed record UpdateUserRoleCommand(UserRole Role);
public sealed record ContentReviewSummary(Guid Id, string ContentType, string Name, Guid CreatedByUserId, DateTime SubmittedAtUtc);

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterUserCommand command, CancellationToken cancellationToken);
    Task<AuthResponse?> LoginAsync(LoginCommand command, CancellationToken cancellationToken);
}

public interface IQuestCatalogService
{
    Task<IReadOnlyList<WorldSummary>> GetWorldsAsync(Guid userId, CancellationToken cancellationToken);
    Task<IReadOnlyList<QuestSummary>?> GetQuestsAsync(Guid userId, Guid worldId, CancellationToken cancellationToken);
    Task<QuestDetail?> GetQuestAsync(Guid userId, Guid questId, CancellationToken cancellationToken);
}

public interface IShopCatalogService
{
    Task<IReadOnlyList<ShopItemSummary>> GetAvailableItemsAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<InventoryEntrySummary>> GetInventoryAsync(Guid userId, CancellationToken cancellationToken);
}

public interface IDuelService
{
    Task<DuelSummary?> CreateAsync(Guid playerId, Guid opponentId, CancellationToken cancellationToken);
    Task<DuelSummary?> GetAsync(Guid playerId, Guid duelId, CancellationToken cancellationToken);
}

public interface ITeacherService
{
    Task<WorldSummary> CreateWorldAsync(Guid teacherId, CreateWorldCommand command, CancellationToken cancellationToken);
    Task<QuestSummary?> CreateQuestAsync(Guid teacherId, Guid worldId, CreateQuestCommand command, CancellationToken cancellationToken);
    Task<Guid?> CreateQuestionAsync(Guid teacherId, Guid questId, CreateQuestionCommand command, CancellationToken cancellationToken);
    Task<DifficultyPrediction> PredictDifficultyAsync(PredictDifficultyCommand command, CancellationToken cancellationToken);
    Task<WorldQuestionCreated?> CreateWorldQuestionAsync(Guid teacherId, Guid worldId, CreateWorldQuestionCommand command, CancellationToken cancellationToken);
    Task<ClassAnalytics?> GetClassAnalyticsAsync(Guid teacherId, Guid classId, CancellationToken cancellationToken);
}

public interface IDifficultyPredictor
{
    Task<DifficultyPrediction> PredictAsync(PredictDifficultyCommand command, CancellationToken cancellationToken);
}

public static class DifficultyXp
{
    public static int For(DifficultyLevel level) => level switch
    {
        DifficultyLevel.Beginner => 10,
        DifficultyLevel.Easy => 20,
        DifficultyLevel.Medium => 40,
        DifficultyLevel.Hard => 70,
        DifficultyLevel.Expert => 100,
        _ => 20
    };
}

public interface IAdminService
{
    Task<IReadOnlyList<AdminUserSummary>> GetUsersAsync(int page, int pageSize, CancellationToken cancellationToken);
    Task<bool> UpdateUserRoleAsync(Guid userId, UserRole role, CancellationToken cancellationToken);
    Task<IReadOnlyList<ContentReviewSummary>> GetPendingContentAsync(CancellationToken cancellationToken);
    Task<bool> ReviewContentAsync(Guid contentId, string contentType, bool approve, CancellationToken cancellationToken);
}
