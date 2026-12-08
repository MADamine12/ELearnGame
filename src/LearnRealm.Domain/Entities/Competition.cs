using LearnRealm.Domain.Enums;

namespace LearnRealm.Domain.Entities;

public sealed class Duel : Entity
{
    public Guid PlayerOneId { get; set; }
    public Guid PlayerTwoId { get; set; }
    public Guid? WinnerId { get; set; }
    public DuelStatus Status { get; set; } = DuelStatus.Waiting;
    public DateTime? PlayerOneJoinedAtUtc { get; set; }
    public DateTime? PlayerTwoJoinedAtUtc { get; set; }
    public DateTime? StartedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public int PlayerOneScore { get; set; }
    public int PlayerTwoScore { get; set; }
    public ICollection<DuelRound> Rounds { get; set; } = new List<DuelRound>();
}

public sealed class DuelRound : Entity
{
    public Guid DuelId { get; set; }
    public Guid QuestionId { get; set; }
    public int RoundNumber { get; set; }
    public DateTime? StartedAtUtc { get; set; }
    public DateTime? DeadlineAtUtc { get; set; }
    public bool? PlayerOneWasCorrect { get; set; }
    public bool? PlayerTwoWasCorrect { get; set; }
    public int? PlayerOneResponseMilliseconds { get; set; }
    public int? PlayerTwoResponseMilliseconds { get; set; }
    public DateTime? PlayerOneAnsweredAtUtc { get; set; }
    public DateTime? PlayerTwoAnsweredAtUtc { get; set; }
    public Duel Duel { get; set; } = null!;
    public Question Question { get; set; } = null!;
}

public sealed class LeaderboardEntry : Entity
{
    public Guid UserId { get; set; }
    public Guid? ClassId { get; set; }
    public LeaderboardPeriod Period { get; set; }
    public DateOnly PeriodStartDate { get; set; }
    public int ExperiencePoints { get; set; }
    public int Rank { get; set; }
    public User User { get; set; } = null!;
    public Class? Class { get; set; }
}
