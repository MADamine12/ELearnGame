namespace LearnRealm.Domain.Enums;

public enum UserRole
{
    Student,
    Teacher,
    Admin
}

public enum SubjectType
{
    Math,
    Programming,
    English,
    Science,
    History,
    Other
}

public enum QuestionType
{
    MultipleChoice,
    TrueFalse,
    FillInTheBlank,
    Ordering,
    CodeOutput
}

public enum DifficultyLevel
{
    Beginner,
    Easy,
    Medium,
    Hard,
    Expert
}

public enum QuestProgressStatus
{
    NotStarted,
    InProgress,
    Completed,
    Failed
}

public enum DuelStatus
{
    Waiting,
    InProgress,
    Completed,
    Cancelled
}

public enum ItemType
{
    Avatar,
    FiftyFifty,
    SkipQuestion,
    ExtraTime,
    DoubleXp,
    StreakFreeze,
    HeartRefill
}

public enum TransactionType
{
    QuestReward,
    QuestionReward,
    Purchase,
    Refund,
    AdministrativeAdjustment
}

public enum CurrencyType
{
    Coins,
    ExperiencePoints
}

public enum LeaderboardPeriod
{
    Weekly,
    AllTime
}

public enum EnrollmentRole
{
    Student,
    TeachingAssistant
}
