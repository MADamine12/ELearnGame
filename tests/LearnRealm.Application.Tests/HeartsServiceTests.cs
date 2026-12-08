using LearnRealm.Application.Models;
using LearnRealm.Application.Services;
using Xunit;

namespace LearnRealm.Application.Tests;

public sealed class HeartsServiceTests
{
    private static readonly DateTime NowUtc = new(2025, 1, 2, 12, 0, 0, DateTimeKind.Utc);
    private readonly HeartsService _service = new();

    [Fact]
    public void Regenerate_AddsOneHeartPerThirtyMinutesAndPreservesRemainder()
    {
        var state = new HeartState(2, NowUtc);

        var result = _service.Regenerate(state, NowUtc.AddMinutes(75));

        Assert.Equal(4, result.Hearts);
        Assert.Equal(NowUtc.AddMinutes(60), result.LastRegeneratedAtUtc);
    }

    [Fact]
    public void Regenerate_CapsAtMaximumAndClearsRegenerationTimestamp()
    {
        var result = _service.Regenerate(
            new HeartState(4, NowUtc),
            NowUtc.AddMinutes(90));

        Assert.Equal(HeartsService.MaximumHearts, result.Hearts);
        Assert.Null(result.LastRegeneratedAtUtc);
    }

    [Fact]
    public void Regenerate_DoesNotRegenerateWhenClockHasNotReachedNextInterval()
    {
        var state = new HeartState(3, NowUtc);

        var result = _service.Regenerate(state, NowUtc.AddMinutes(29));

        Assert.Equal(3, result.Hearts);
        Assert.Equal(NowUtc, result.LastRegeneratedAtUtc);
    }

    [Fact]
    public void LoseHeart_RegeneratesDueHeartsBeforeTakingOne()
    {
        var result = _service.LoseHeart(
            new HeartState(2, NowUtc),
            NowUtc.AddMinutes(30));

        Assert.True(result.HeartLost);
        Assert.Equal(2, result.State.Hearts);
        Assert.Equal(NowUtc.AddMinutes(30), result.State.LastRegeneratedAtUtc);
    }

    [Fact]
    public void LoseHeart_DoesNotGoBelowZero()
    {
        var result = _service.LoseHeart(new HeartState(0, NowUtc), NowUtc);

        Assert.False(result.HeartLost);
        Assert.Equal(0, result.State.Hearts);
    }

    [Fact]
    public void Refill_RestoresMaximumHeartsAndClearsTimestamp()
    {
        var result = _service.Refill(NowUtc);

        Assert.Equal(HeartsService.MaximumHearts, result.Hearts);
        Assert.Null(result.LastRegeneratedAtUtc);
    }

    [Fact]
    public void Regenerate_RejectsHeartCountAboveMaximum() =>
        Assert.Throws<ArgumentOutOfRangeException>(
            () => _service.Regenerate(new HeartState(6, NowUtc), NowUtc));
}
