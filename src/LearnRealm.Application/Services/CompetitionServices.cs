using LearnRealm.Application.Abstractions;
using LearnRealm.Application.Models;

namespace LearnRealm.Application.Services;

public sealed class LeaderboardService(ILeaderboardRepository repository) : ILeaderboardService
{
    public IReadOnlyList<LeaderboardRow> Rank(IEnumerable<LeaderboardCandidate> candidates)
    {
        ArgumentNullException.ThrowIfNull(candidates);

        return candidates
            .OrderByDescending(candidate => candidate.ExperiencePoints)
            .ThenBy(candidate => candidate.UpdatedAtUtc)
            .ThenBy(candidate => candidate.UserId)
            .Select((candidate, index) => new LeaderboardRow(
                candidate.UserId,
                candidate.DisplayName,
                candidate.ExperiencePoints,
                index + 1))
            .ToArray();
    }

    public async Task<IReadOnlyList<LeaderboardRow>> GetAsync(
        LeaderboardQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (query.Limit is < 1 or > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(query), "Leaderboard limit must be between 1 and 100.");
        }

        var candidates = await repository.GetCandidatesAsync(query, cancellationToken);
        return Rank(candidates).Take(query.Limit).ToArray();
    }
}

public sealed class DuelScoringService(DuelScorePolicy? policy = null) : IDuelScoringService
{
    private readonly DuelScorePolicy _policy = policy ?? new DuelScorePolicy();

    public int CalculateScore(bool answeredCorrectly, int responseMilliseconds)
    {
        if (responseMilliseconds < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(responseMilliseconds));
        }

        if (_policy.BaseCorrectAnswerPoints < 0 ||
            _policy.MaximumSpeedBonusPoints < 0 ||
            _policy.MaximumSpeedBonusWindowMilliseconds <= 0)
        {
            throw new InvalidOperationException("Duel scoring policy values are invalid.");
        }

        if (!answeredCorrectly)
        {
            return 0;
        }

        var remainingWindow = Math.Max(0, _policy.MaximumSpeedBonusWindowMilliseconds - responseMilliseconds);
        var speedBonus = (int)Math.Ceiling(
            (double)remainingWindow * _policy.MaximumSpeedBonusPoints /
            _policy.MaximumSpeedBonusWindowMilliseconds);
        return checked(_policy.BaseCorrectAnswerPoints + speedBonus);
    }
}

public sealed class CertificateEligibilityService : ICertificateEligibilityService
{
    public bool IsWorldComplete(
        IReadOnlyCollection<Guid> requiredQuestIds,
        IReadOnlySet<Guid> completedQuestIds)
    {
        ArgumentNullException.ThrowIfNull(requiredQuestIds);
        ArgumentNullException.ThrowIfNull(completedQuestIds);
        return requiredQuestIds.Count > 0 && requiredQuestIds.All(completedQuestIds.Contains);
    }
}
