using LearnRealm.Domain.Enums;

namespace LearnRealm.Domain.Entities;

public sealed class QuestionAttempt : Entity
{
    public Guid UserId { get; set; }
    public Guid QuestionId { get; set; }
    public Guid QuestionSessionId { get; set; }
    public Guid? SelectedAnswerOptionId { get; set; }
    public string? SubmittedAnswer { get; set; }
    public bool IsCorrect { get; set; }
    public int DurationMilliseconds { get; set; }
    public int ExperienceAwarded { get; set; }
    public DateTime StartedAtUtc { get; set; }
    public DateTime AnsweredAtUtc { get; set; }
    public DateTime? ReviewDueAtUtc { get; set; }
    public int ReviewIntervalDays { get; set; }

    public User User { get; set; } = null!;
    public Question Question { get; set; } = null!;
    public QuestionSession QuestionSession { get; set; } = null!;
    public AnswerOption? SelectedAnswerOption { get; set; }
}

public sealed class QuestionSession : Entity
{
    public Guid UserId { get; set; }
    public Guid QuestionId { get; set; }
    public DateTime StartedAtUtc { get; set; }
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime? ConsumedAtUtc { get; set; }
    public User User { get; set; } = null!;
    public Question Question { get; set; } = null!;
}

public sealed class QuestProgress : Entity
{
    public Guid UserId { get; set; }
    public Guid QuestId { get; set; }
    public QuestProgressStatus Status { get; set; } = QuestProgressStatus.NotStarted;
    public int CorrectAnswers { get; set; }
    public int TotalQuestions { get; set; }
    public int ExperienceAwarded { get; set; }
    public DateTime? StartedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }

    public User User { get; set; } = null!;
    public Quest Quest { get; set; } = null!;
}

public sealed class Streak : Entity
{
    public Guid UserId { get; set; }
    public int CurrentDays { get; set; }
    public int BestDays { get; set; }
    public DateOnly? LastQuestCompletionDate { get; set; }
    public int StreakFreezesAvailable { get; set; }
    public User User { get; set; } = null!;
}

public sealed class Achievement : Entity
{
    public string Key { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? IconUrl { get; set; }
    public string Rule { get; set; } = string.Empty;
    public int ExperienceReward { get; set; }
    public ICollection<UserAchievement> EarnedByUsers { get; set; } = new List<UserAchievement>();
}

public sealed class UserAchievement : Entity
{
    public Guid UserId { get; set; }
    public Guid AchievementId { get; set; }
    public DateTime EarnedAtUtc { get; set; } = DateTime.UtcNow;
    public User User { get; set; } = null!;
    public Achievement Achievement { get; set; } = null!;
}
