using System.Text;
using LearnRealm.Application.Abstractions;
using LearnRealm.Application.Models;
using LearnRealm.Domain.Entities;
using LearnRealm.Domain.Enums;

namespace LearnRealm.Application.Services;

public sealed class AnswerValidationService : IAnswerValidationService
{
    public AnswerValidationResult Validate(Question question, QuestionAnswerSubmission submission)
    {
        ArgumentNullException.ThrowIfNull(question);
        ArgumentNullException.ThrowIfNull(submission);

        var correct = question.Type switch
        {
            QuestionType.MultipleChoice or QuestionType.TrueFalse =>
                submission.SelectedAnswerOptionId is Guid optionId &&
                question.AnswerOptions.Any(option => option.Id == optionId && option.IsCorrect),
            QuestionType.FillInTheBlank =>
                MatchesText(question.CorrectAnswer, submission.Answer, StringComparison.OrdinalIgnoreCase),
            QuestionType.Ordering =>
                MatchesText(question.CorrectAnswer, submission.Answer, StringComparison.Ordinal),
            QuestionType.CodeOutput =>
                MatchesCodeOutput(question.CorrectAnswer, submission.Answer),
            _ => false
        };

        return new AnswerValidationResult(correct);
    }

    private static bool MatchesText(string? expected, string? submitted, StringComparison comparison)
    {
        if (expected is null || submitted is null)
        {
            return false;
        }

        var normalizedExpected = expected.Trim().Normalize(NormalizationForm.FormKC);
        var normalizedSubmitted = submitted.Trim().Normalize(NormalizationForm.FormKC);
        return string.Equals(normalizedExpected, normalizedSubmitted, comparison);
    }

    private static bool MatchesCodeOutput(string? expected, string? submitted)
    {
        if (expected is null || submitted is null)
        {
            return false;
        }

        var normalizedExpected = expected.Replace("\r\n", "\n", StringComparison.Ordinal).Trim();
        var normalizedSubmitted = submitted.Replace("\r\n", "\n", StringComparison.Ordinal).Trim();
        return string.Equals(normalizedExpected, normalizedSubmitted, StringComparison.Ordinal);
    }
}

public sealed class AntiCheatService : IAntiCheatService
{
    public const int MinimumAnswerMilliseconds = 250;
    public const int MaximumAttemptsPerMinute = 60;
    public const int AllowedClockSkewSeconds = 5;

    public AntiCheatResult ValidateAttempt(
        DateTime serverStartedAtUtc,
        DateTime answeredAtUtc,
        DateTime serverNowUtc,
        int timeLimitSeconds,
        int attemptsInCurrentMinute)
    {
        if (timeLimitSeconds <= 0 ||
            attemptsInCurrentMinute < 0 ||
            serverStartedAtUtc > serverNowUtc ||
            answeredAtUtc < serverStartedAtUtc ||
            answeredAtUtc > serverNowUtc.AddSeconds(AllowedClockSkewSeconds))
        {
            return new AntiCheatResult(false, AntiCheatFailure.InvalidTimestamp);
        }

        if (attemptsInCurrentMinute >= MaximumAttemptsPerMinute)
        {
            return new AntiCheatResult(false, AntiCheatFailure.RateLimitExceeded);
        }

        var elapsedMilliseconds = (answeredAtUtc - serverStartedAtUtc).TotalMilliseconds;
        if (elapsedMilliseconds < MinimumAnswerMilliseconds)
        {
            return new AntiCheatResult(false, AntiCheatFailure.AnswerTooFast);
        }

        if (elapsedMilliseconds > timeLimitSeconds * 1000d)
        {
            return new AntiCheatResult(false, AntiCheatFailure.TimeLimitExceeded);
        }

        return new AntiCheatResult(true, AntiCheatFailure.None);
    }
}
