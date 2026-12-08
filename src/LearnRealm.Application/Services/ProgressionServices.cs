using LearnRealm.Application.Abstractions;
using LearnRealm.Application.Models;
using LearnRealm.Domain.Enums;

namespace LearnRealm.Application.Services;

public sealed class XpService(XpPolicy? policy = null) : IXpService
{
    private readonly XpPolicy _policy = policy ?? new XpPolicy();

    public int CalculateCorrectAnswerXp(DifficultyLevel difficulty, int consecutiveCorrectAnswers)
    {
        if (consecutiveCorrectAnswers < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(consecutiveCorrectAnswers));
        }

        if (_policy.BaseXpPerCorrectAnswer < 0 ||
            _policy.StreakBonusPerAnswer < 0 ||
            _policy.MaximumStreakBonus < 0)
        {
            throw new InvalidOperationException("XP policy values cannot be negative.");
        }

        var multiplier = difficulty switch
        {
            DifficultyLevel.Beginner => 0.5m,
            DifficultyLevel.Easy => 0.75m,
            DifficultyLevel.Medium => 1m,
            DifficultyLevel.Hard => 1.5m,
            DifficultyLevel.Expert => 2m,
            _ => throw new ArgumentOutOfRangeException(nameof(difficulty))
        };
        var streakBonus = Math.Min(
            consecutiveCorrectAnswers * _policy.StreakBonusPerAnswer,
            _policy.MaximumStreakBonus);
        var experience = _policy.BaseXpPerCorrectAnswer * multiplier * (1m + streakBonus);
        if (experience > int.MaxValue)
        {
            throw new OverflowException("The calculated XP reward exceeds the supported range.");
        }

        return (int)Math.Round(experience, MidpointRounding.AwayFromZero);
    }

    public long GetXpForLevel(int level)
    {
        if (level < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(level), "Level must be at least 1.");
        }

        var threshold = Math.Ceiling(100d * Math.Pow(level, 1.5d));
        if (!double.IsFinite(threshold) || threshold > long.MaxValue)
        {
            throw new OverflowException("The level threshold exceeds the supported XP range.");
        }

        return (long)threshold;
    }

    public int GetLevelForTotalXp(long experiencePoints)
    {
        if (experiencePoints < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(experiencePoints));
        }

        var low = 0;
        var high = 1;
        while (IsThresholdAtOrBelow(high, experiencePoints))
        {
            low = high;
            if (high == int.MaxValue)
            {
                return high;
            }

            high = high > int.MaxValue / 2 ? int.MaxValue : high * 2;
        }

        while (low + 1 < high)
        {
            var middle = low + (high - low) / 2;
            if (IsThresholdAtOrBelow(middle, experiencePoints))
            {
                low = middle;
            }
            else
            {
                high = middle;
            }
        }

        return low;
    }

    private static bool IsThresholdAtOrBelow(int level, long experiencePoints)
    {
        if (level == 0)
        {
            return true;
        }

        var threshold = Math.Ceiling(100d * Math.Pow(level, 1.5d));
        return double.IsFinite(threshold) && threshold <= experiencePoints;
    }
}

public sealed class HeartsService : IHeartsService
{
    public const int MaximumHearts = 5;
    public static readonly TimeSpan RegenerationInterval = TimeSpan.FromMinutes(30);

    public HeartState Regenerate(HeartState state, DateTime nowUtc)
    {
        Validate(state);
        if (state.Hearts == MaximumHearts)
        {
            return state with { LastRegeneratedAtUtc = null };
        }

        var lastRegenerated = state.LastRegeneratedAtUtc ?? nowUtc;
        if (nowUtc <= lastRegenerated)
        {
            return state with { LastRegeneratedAtUtc = lastRegenerated };
        }

        var elapsedIntervals = (nowUtc - lastRegenerated).Ticks / RegenerationInterval.Ticks;
        var restored = (int)Math.Min(elapsedIntervals, MaximumHearts - state.Hearts);
        if (restored == 0)
        {
            return state with { LastRegeneratedAtUtc = lastRegenerated };
        }

        var hearts = state.Hearts + restored;
        DateTime? nextRegenerationAt = hearts == MaximumHearts
            ? null
            : lastRegenerated.AddTicks(restored * RegenerationInterval.Ticks);

        return new HeartState(hearts, nextRegenerationAt);
    }

    public HeartLossResult LoseHeart(HeartState state, DateTime nowUtc)
    {
        var regenerated = Regenerate(state, nowUtc);
        if (regenerated.Hearts == 0)
        {
            return new HeartLossResult(regenerated, false);
        }

        var remaining = regenerated.Hearts - 1;
        var lastRegeneratedAt = regenerated.Hearts == MaximumHearts
            ? nowUtc
            : regenerated.LastRegeneratedAtUtc ?? nowUtc;

        return new HeartLossResult(
            new HeartState(remaining, lastRegeneratedAt),
            true);
    }

    public HeartState Refill(DateTime nowUtc) => new(MaximumHearts, null);

    private static void Validate(HeartState state)
    {
        if (state.Hearts is < 0 or > MaximumHearts)
        {
            throw new ArgumentOutOfRangeException(nameof(state), "Hearts must be between zero and the maximum.");
        }
    }
}

public sealed class StreakService : IStreakService
{
    public StreakState CompleteQuest(StreakState state, DateOnly completionDate)
    {
        if (state.CurrentDays < 0 || state.BestDays < 0 || state.StreakFreezesAvailable < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(state), "Streak values cannot be negative.");
        }

        if (state.LastQuestCompletionDate is null)
        {
            return StartStreak(state, completionDate, state.StreakFreezesAvailable);
        }

        var daysSinceLastCompletion = completionDate.DayNumber - state.LastQuestCompletionDate.Value.DayNumber;
        if (daysSinceLastCompletion < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(completionDate), "Completion date cannot move backwards.");
        }

        if (daysSinceLastCompletion == 0)
        {
            return state;
        }

        if (daysSinceLastCompletion == 1)
        {
            return StartStreak(state, completionDate, state.StreakFreezesAvailable, state.CurrentDays + 1);
        }

        if (daysSinceLastCompletion == 2 && state.StreakFreezesAvailable > 0 && state.CurrentDays > 0)
        {
            return StartStreak(state, completionDate, state.StreakFreezesAvailable - 1, state.CurrentDays + 1);
        }

        return StartStreak(state, completionDate, state.StreakFreezesAvailable);
    }

    private static StreakState StartStreak(
        StreakState state,
        DateOnly completionDate,
        int freezes,
        int currentDays = 1)
    {
        return state with
        {
            CurrentDays = currentDays,
            BestDays = Math.Max(state.BestDays, currentDays),
            LastQuestCompletionDate = completionDate,
            StreakFreezesAvailable = freezes
        };
    }
}

public sealed class AdaptiveDifficultyService : IAdaptiveDifficultyService
{
    public AdaptiveDifficultyState RecordAnswer(AdaptiveDifficultyState state, bool isCorrect)
    {
        if (!Enum.IsDefined(state.Difficulty) ||
            state.ConsecutiveCorrectAnswers < 0 ||
            state.ConsecutiveWrongAnswers < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(state), "Adaptive difficulty state is invalid.");
        }

        var correctStreak = isCorrect ? state.ConsecutiveCorrectAnswers + 1 : 0;
        var wrongStreak = isCorrect ? 0 : state.ConsecutiveWrongAnswers + 1;
        var difficulty = state.Difficulty;

        if (correctStreak >= 3)
        {
            difficulty = (DifficultyLevel)Math.Min((int)difficulty + 1, (int)DifficultyLevel.Expert);
            correctStreak = 0;
        }
        else if (wrongStreak >= 2)
        {
            difficulty = (DifficultyLevel)Math.Max((int)difficulty - 1, (int)DifficultyLevel.Beginner);
            wrongStreak = 0;
        }

        return new AdaptiveDifficultyState(difficulty, correctStreak, wrongStreak);
    }
}

public sealed class SpacedRepetitionService : ISpacedRepetitionService
{
    private static readonly int[] Intervals = [1, 3, 7, 14];

    public int GetNextIntervalDays(int currentIntervalDays, bool answeredCorrectly)
    {
        if (!answeredCorrectly)
        {
            return Intervals[0];
        }

        var currentIndex = Array.IndexOf(Intervals, currentIntervalDays);
        if (currentIntervalDays == 0)
        {
            return Intervals[0];
        }

        if (currentIndex < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(currentIntervalDays), "Interval must be 0, 1, 3, 7, or 14 days.");
        }

        return Intervals[Math.Min(currentIndex + 1, Intervals.Length - 1)];
    }

    public DateTime GetNextReviewAtUtc(DateTime answeredAtUtc, int currentIntervalDays, bool answeredCorrectly) =>
        answeredAtUtc.AddDays(GetNextIntervalDays(currentIntervalDays, answeredCorrectly));
}

public sealed class BossBattleService : IBossBattleService
{
    public BossBattleState Start(int bossHealth, int damagePerCorrectAnswer, DateTime startedAtUtc, TimeSpan timeLimit)
    {
        if (bossHealth <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(bossHealth));
        }

        if (damagePerCorrectAnswer <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(damagePerCorrectAnswer));
        }

        if (timeLimit <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(timeLimit));
        }

        return new BossBattleState(bossHealth, damagePerCorrectAnswer, startedAtUtc.Add(timeLimit));
    }

    public BossAnswerResult RecordAnswer(BossBattleState state, bool isCorrect, DateTime answeredAtUtc)
    {
        if (state.IsCompleted || state.IsFailed)
        {
            return new BossAnswerResult(state, false, false, false);
        }

        if (state.BossHealthRemaining <= 0 || state.DamagePerCorrectAnswer <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(state), "Boss battle state is invalid.");
        }

        if (answeredAtUtc >= state.DeadlineUtc)
        {
            var failed = state with { IsFailed = true };
            return new BossAnswerResult(failed, false, false, false);
        }

        if (!isCorrect)
        {
            return new BossAnswerResult(state, true, false, false);
        }

        var remainingHealth = Math.Max(0, state.BossHealthRemaining - state.DamagePerCorrectAnswer);
        var defeated = remainingHealth == 0;
        var updated = state with { BossHealthRemaining = remainingHealth, IsCompleted = defeated };
        return new BossAnswerResult(updated, true, defeated, defeated);
    }
}
