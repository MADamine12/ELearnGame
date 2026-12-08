using LearnRealm.Domain.Enums;

namespace LearnRealm.Domain.Entities;

public sealed class Class : Entity
{
    public Guid TeacherUserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? JoinCode { get; set; }
    public bool IsActive { get; set; } = true;
    public ICollection<Enrollment> Enrollments { get; set; } = new List<Enrollment>();
    public ICollection<LeaderboardEntry> LeaderboardEntries { get; set; } = new List<LeaderboardEntry>();
}

public sealed class Enrollment : Entity
{
    public Guid ClassId { get; set; }
    public Guid UserId { get; set; }
    public EnrollmentRole Role { get; set; } = EnrollmentRole.Student;
    public DateTime EnrolledAtUtc { get; set; } = DateTime.UtcNow;
    public Class Class { get; set; } = null!;
    public User User { get; set; } = null!;
}

public sealed class Certificate : Entity
{
    public Guid UserId { get; set; }
    public Guid WorldId { get; set; }
    public Guid? QuestId { get; set; }
    public string CertificateNumber { get; set; } = string.Empty;
    public string? DocumentUrl { get; set; }
    public DateTime IssuedAtUtc { get; set; } = DateTime.UtcNow;
    public User User { get; set; } = null!;
    public Quest? Quest { get; set; }
}
