using System.Security.Cryptography;
using LearnRealm.Application.Abstractions;
using LearnRealm.Domain.Entities;
using LearnRealm.Domain.Enums;

namespace LearnRealm.Application.Services;

public sealed class PowerUpService : IPowerUpService
{
    public IReadOnlyList<Guid> ApplyFiftyFifty(Question question)
    {
        ArgumentNullException.ThrowIfNull(question);
        if (question.Type != QuestionType.MultipleChoice)
        {
            throw new InvalidOperationException("The Fifty-Fifty power-up is only valid for multiple-choice questions.");
        }

        var correctOptions = question.AnswerOptions.Where(option => option.IsCorrect).ToArray();
        var incorrectOptions = question.AnswerOptions.Where(option => !option.IsCorrect).ToList();
        if (correctOptions.Length != 1 || incorrectOptions.Count < 2)
        {
            throw new InvalidOperationException("Fifty-Fifty requires one correct and at least two incorrect options.");
        }

        for (var index = incorrectOptions.Count - 1; index > 0; index--)
        {
            var swapIndex = RandomNumberGenerator.GetInt32(index + 1);
            (incorrectOptions[index], incorrectOptions[swapIndex]) =
                (incorrectOptions[swapIndex], incorrectOptions[index]);
        }

        var removedIds = incorrectOptions.Take(2).Select(option => option.Id).ToHashSet();
        return question.AnswerOptions
            .Where(option => !removedIds.Contains(option.Id))
            .Select(option => option.Id)
            .ToArray();
    }

    public int AddExtraTime(int currentTimeLimitSeconds, int extraSeconds)
    {
        if (currentTimeLimitSeconds <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(currentTimeLimitSeconds));
        }

        if (extraSeconds <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(extraSeconds));
        }

        return checked(currentTimeLimitSeconds + extraSeconds);
    }

    public int ApplyDoubleXp(int experiencePoints, bool isActive)
    {
        if (experiencePoints < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(experiencePoints));
        }

        return isActive ? checked(experiencePoints * 2) : experiencePoints;
    }

    public bool ShouldLoseHeart(bool answeredCorrectly, bool skipQuestionUsed) =>
        !answeredCorrectly && !skipQuestionUsed;
}
