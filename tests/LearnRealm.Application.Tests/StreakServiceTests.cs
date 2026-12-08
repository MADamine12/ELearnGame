using LearnRealm.Application.Models;
using LearnRealm.Application.Services;
using Xunit;

namespace LearnRealm.Application.Tests;

public sealed class StreakServiceTests
{
    private static readonly DateOnly DayOne = new(2025, 1, 1);
    private readonly StreakService _service = new();

    [Fact]
    public void CompleteQuest_StartsAStreakWhenThereIsNoPreviousCompletion()
    {
        var result = _service.CompleteQuest(new StreakState(0, 0, null, 2), DayOne);

        Assert.Equal(1, result.CurrentDays);
        Assert.Equal(1, result.BestDays);
        Assert.Equal(DayOne, result.LastQuestCompletionDate);
        Assert.Equal(2, result.StreakFreezesAvailable);
    }

    [Fact]
    public void CompleteQuest_DoesNotIncreaseStreakTwiceOnTheSameDay()
    {
        var state = new StreakState(4, 6, DayOne, 1);

        var result = _service.CompleteQuest(state, DayOne);

        Assert.Equal(state, result);
    }

    [Fact]
    public void CompleteQuest_IncreasesStreakOnTheFollowingDay()
    {
        var result = _service.CompleteQuest(
            new StreakState(4, 4, DayOne, 1),
            DayOne.AddDays(1));

        Assert.Equal(5, result.CurrentDays);
        Assert.Equal(5, result.BestDays);
        Assert.Equal(1, result.StreakFreezesAvailable);
    }

    [Fact]
    public void CompleteQuest_ResetsStreakAfterMissedDayWithoutFreeze()
    {
        var result = _service.CompleteQuest(
            new StreakState(4, 6, DayOne, 0),
            DayOne.AddDays(2));

        Assert.Equal(1, result.CurrentDays);
        Assert.Equal(6, result.BestDays);
    }

    [Fact]
    public void CompleteQuest_ConsumesFreezeForOneMissedDay()
    {
        var result = _service.CompleteQuest(
            new StreakState(4, 4, DayOne, 1),
            DayOne.AddDays(2));

        Assert.Equal(5, result.CurrentDays);
        Assert.Equal(5, result.BestDays);
        Assert.Equal(0, result.StreakFreezesAvailable);
    }

    [Fact]
    public void CompleteQuest_DoesNotUseFreezeForMultipleMissedDays()
    {
        var result = _service.CompleteQuest(
            new StreakState(4, 6, DayOne, 1),
            DayOne.AddDays(3));

        Assert.Equal(1, result.CurrentDays);
        Assert.Equal(6, result.BestDays);
        Assert.Equal(1, result.StreakFreezesAvailable);
    }

    [Fact]
    public void CompleteQuest_RejectsCompletionDatesThatMoveBackwards()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            _service.CompleteQuest(
                new StreakState(4, 4, DayOne, 0),
                DayOne.AddDays(-1)));
    }
}
