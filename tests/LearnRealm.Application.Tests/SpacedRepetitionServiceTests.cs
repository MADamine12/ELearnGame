using LearnRealm.Application.Services;
using Xunit;

namespace LearnRealm.Application.Tests;

public sealed class SpacedRepetitionServiceTests
{
    private readonly SpacedRepetitionService _service = new();

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 3)]
    [InlineData(3, 7)]
    [InlineData(7, 14)]
    [InlineData(14, 14)]
    public void GetNextIntervalDays_AdvancesSuccessfulReviews(int currentDays, int expectedDays) =>
        Assert.Equal(expectedDays, _service.GetNextIntervalDays(currentDays, answeredCorrectly: true));

    [Fact]
    public void GetNextIntervalDays_ResetsIncorrectReviewToOneDay() =>
        Assert.Equal(1, _service.GetNextIntervalDays(14, answeredCorrectly: false));

    [Fact]
    public void GetNextIntervalDays_RejectsUnknownIntervalForCorrectReview() =>
        Assert.Throws<ArgumentOutOfRangeException>(
            () => _service.GetNextIntervalDays(2, answeredCorrectly: true));

    [Fact]
    public void GetNextReviewAtUtc_AddsTheCalculatedInterval()
    {
        var answeredAtUtc = new DateTime(2025, 1, 1, 12, 30, 0, DateTimeKind.Utc);

        var result = _service.GetNextReviewAtUtc(answeredAtUtc, 3, answeredCorrectly: true);

        Assert.Equal(answeredAtUtc.AddDays(7), result);
    }
}
