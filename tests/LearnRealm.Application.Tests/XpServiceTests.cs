using LearnRealm.Application.Services;
using LearnRealm.Domain.Enums;
using Xunit;

namespace LearnRealm.Application.Tests;

public sealed class XpServiceTests
{
    private readonly XpService _service = new();

    [Theory]
    [InlineData(DifficultyLevel.Beginner, 5)]
    [InlineData(DifficultyLevel.Easy, 8)]
    [InlineData(DifficultyLevel.Medium, 10)]
    [InlineData(DifficultyLevel.Hard, 15)]
    [InlineData(DifficultyLevel.Expert, 20)]
    public void CalculateCorrectAnswerXp_AppliesDifficultyMultiplier(
        DifficultyLevel difficulty,
        int expectedXp)
    {
        Assert.Equal(expectedXp, _service.CalculateCorrectAnswerXp(difficulty, 0));
    }

    [Fact]
    public void CalculateCorrectAnswerXp_AppliesAndCapsStreakBonus()
    {
        Assert.Equal(11, _service.CalculateCorrectAnswerXp(DifficultyLevel.Medium, 1));
        Assert.Equal(15, _service.CalculateCorrectAnswerXp(DifficultyLevel.Medium, 10));
        Assert.Equal(15, _service.CalculateCorrectAnswerXp(DifficultyLevel.Medium, 100));
    }

    [Theory]
    [InlineData(1, 100)]
    [InlineData(2, 283)]
    [InlineData(3, 520)]
    public void GetXpForLevel_CalculatesCeilingThreshold(int level, long expectedXp) =>
        Assert.Equal(expectedXp, _service.GetXpForLevel(level));

    [Theory]
    [InlineData(0, 0)]
    [InlineData(99, 0)]
    [InlineData(100, 1)]
    [InlineData(282, 1)]
    [InlineData(283, 2)]
    [InlineData(519, 2)]
    [InlineData(520, 3)]
    public void GetLevelForTotalXp_ReturnsLevelAtThreshold(long totalXp, int expectedLevel) =>
        Assert.Equal(expectedLevel, _service.GetLevelForTotalXp(totalXp));

    [Fact]
    public void GetXpForLevel_RejectsLevelsBelowOne() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => _service.GetXpForLevel(0));

    [Fact]
    public void GetLevelForTotalXp_RejectsNegativeXp() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => _service.GetLevelForTotalXp(-1));

    [Fact]
    public void CalculateCorrectAnswerXp_RejectsNegativeStreak() =>
        Assert.Throws<ArgumentOutOfRangeException>(
            () => _service.CalculateCorrectAnswerXp(DifficultyLevel.Medium, -1));
}
