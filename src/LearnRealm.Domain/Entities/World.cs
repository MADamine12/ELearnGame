using LearnRealm.Domain.Enums;

namespace LearnRealm.Domain.Entities;

public sealed class World : Entity
{
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public SubjectType Subject { get; set; }
    public int SortOrder { get; set; }
    public bool IsPublished { get; set; }
    public bool IsRejected { get; set; }
    public Guid CreatedByUserId { get; set; }
    public ICollection<Quest> Quests { get; set; } = new List<Quest>();
}

public sealed class Quest : Entity
{
    public Guid WorldId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public int RequiredLevel { get; set; }
    public int ExperienceReward { get; set; }
    public int CoinReward { get; set; }
    public DifficultyLevel Difficulty { get; set; }
    public bool IsBossQuest { get; set; }
    public int? BossHealth { get; set; }
    public int? TimeLimitSeconds { get; set; }
    public bool IsPublished { get; set; }
    public bool IsRejected { get; set; }

    public World World { get; set; } = null!;
    public ICollection<Question> Questions { get; set; } = new List<Question>();
    public ICollection<QuestProgress> Progresses { get; set; } = new List<QuestProgress>();
    public ICollection<Certificate> Certificates { get; set; } = new List<Certificate>();
}

public sealed class Question : Entity
{
    public Guid QuestId { get; set; }
    public string Prompt { get; set; } = string.Empty;
    public QuestionType Type { get; set; }
    public DifficultyLevel Difficulty { get; set; }
    public string? Explanation { get; set; }
    public string? CorrectAnswer { get; set; }
    public int SortOrder { get; set; }
    public int TimeLimitSeconds { get; set; } = 30;
    public bool IsPublished { get; set; }
    public bool IsRejected { get; set; }

    public Quest Quest { get; set; } = null!;
    public ICollection<AnswerOption> AnswerOptions { get; set; } = new List<AnswerOption>();
    public ICollection<QuestionAttempt> Attempts { get; set; } = new List<QuestionAttempt>();
}

public sealed class AnswerOption : Entity
{
    public Guid QuestionId { get; set; }
    public string Text { get; set; } = string.Empty;
    public bool IsCorrect { get; set; }
    public int SortOrder { get; set; }
    public Question Question { get; set; } = null!;
}
