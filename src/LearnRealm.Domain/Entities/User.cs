using LearnRealm.Domain.Enums;

namespace LearnRealm.Domain.Entities;

public sealed class User : Entity
{
    public string UserName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public UserRole Role { get; set; } = UserRole.Student;
    public bool IsActive { get; set; } = true;
    public int ExperiencePoints { get; set; }
    public int Coins { get; set; }
    public int Hearts { get; set; } = 5;
    public DateTime? HeartsLastRegeneratedAtUtc { get; set; }
    public DifficultyLevel CurrentDifficulty { get; set; } = DifficultyLevel.Beginner;
    public int ConsecutiveCorrectAnswers { get; set; }
    public int AdaptiveConsecutiveCorrectAnswers { get; set; }
    public int ConsecutiveWrongAnswers { get; set; }

    public Profile? Profile { get; set; }
    public Streak? Streak { get; set; }
    public ICollection<QuestionAttempt> QuestionAttempts { get; set; } = new List<QuestionAttempt>();
    public ICollection<QuestProgress> QuestProgresses { get; set; } = new List<QuestProgress>();
    public ICollection<UserAchievement> Achievements { get; set; } = new List<UserAchievement>();
    public ICollection<Inventory> Inventory { get; set; } = new List<Inventory>();
    public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
    public ICollection<Certificate> Certificates { get; set; } = new List<Certificate>();
}

public sealed class Profile : Entity
{
    public Guid UserId { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
    public string? Biography { get; set; }
    public User User { get; set; } = null!;
}
