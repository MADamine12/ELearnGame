using LearnRealm.Application.Abstractions;
using LearnRealm.Application.Models;
using LearnRealm.Domain.Entities;

namespace LearnRealm.Application.Services;

public sealed class AchievementService : IAchievementService
{
    public IReadOnlyList<Achievement> GetNewlyEarned(
        AchievementStats stats,
        IEnumerable<Achievement> achievements,
        IEnumerable<string> alreadyEarnedKeys)
    {
        ArgumentNullException.ThrowIfNull(stats);
        ArgumentNullException.ThrowIfNull(achievements);
        ArgumentNullException.ThrowIfNull(alreadyEarnedKeys);

        var earnedKeys = new HashSet<string>(alreadyEarnedKeys, StringComparer.OrdinalIgnoreCase);
        return achievements
            .Where(achievement =>
                !earnedKeys.Contains(achievement.Key) &&
                MeetsRule(achievement.Rule, stats))
            .ToArray();
    }

    private static bool MeetsRule(string rule, AchievementStats stats)
    {
        var parts = rule.Split(">=", StringSplitOptions.TrimEntries);
        if (parts.Length != 2 || !int.TryParse(parts[1], out var threshold) || threshold < 0)
        {
            return false;
        }

        var currentValue = parts[0] switch
        {
            "CompletedQuestCount" => stats.CompletedQuestCount,
            "CurrentStreakDays" => stats.CurrentStreakDays,
            "CorrectAnswerCount" => stats.CorrectAnswerCount,
            "PerfectBossQuestCount" => stats.PerfectBossQuestCount,
            _ => -1
        };

        return currentValue >= threshold && currentValue >= 0;
    }
}
