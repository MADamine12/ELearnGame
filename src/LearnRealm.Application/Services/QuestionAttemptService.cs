using LearnRealm.Application.Abstractions;
using LearnRealm.Application.Models;
using LearnRealm.Domain.Entities;

namespace LearnRealm.Application.Services;

public sealed class QuestionAttemptService(
    IQuestionAttemptRepository repository,
    IAnswerValidationService answerValidation,
    IAntiCheatService antiCheat,
    IHeartsService heartsService,
    IXpService xpService,
    IAdaptiveDifficultyService adaptiveDifficulty,
    ISpacedRepetitionService spacedRepetition,
    TimeProvider timeProvider) : IQuestionAttemptService
{
    public Task<QuestionStartResponse?> StartAsync(
        Guid userId,
        Guid questionId,
        CancellationToken cancellationToken = default)
    {
        if (userId == Guid.Empty || questionId == Guid.Empty)
        {
            throw new ArgumentException("Valid user and question IDs are required.");
        }

        return repository.StartQuestionAsync(userId, questionId, cancellationToken);
    }

    public async Task<AttemptSubmissionResult> SubmitAsync(
        SubmitQuestionAnswerCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        ArgumentNullException.ThrowIfNull(command.Answer);
        if (command.UserId == Guid.Empty || command.QuestionId == Guid.Empty || command.SessionId == Guid.Empty)
        {
            throw new ArgumentException("Valid user, question, and session IDs are required.", nameof(command));
        }

        var context = await repository.GetContextAsync(
            command.UserId,
            command.QuestionId,
            command.SessionId,
            cancellationToken);
        if (context is null)
        {
            return new AttemptSubmissionResult(AttemptSubmissionStatus.QuestionUnavailable);
        }

        if (context.ConsecutiveCorrectAnswers < 0 ||
            context.CurrentReviewIntervalDays < 0 ||
            context.AttemptsInCurrentMinute < 0)
        {
            throw new InvalidOperationException("The stored attempt context contains invalid values.");
        }

        var nowUtc = timeProvider.GetUtcNow().UtcDateTime;
        var antiCheatResult = antiCheat.ValidateAttempt(
            context.ServerStartedAtUtc,
            nowUtc,
            nowUtc,
            context.Question.TimeLimitSeconds,
            context.AttemptsInCurrentMinute);
        if (!antiCheatResult.IsAllowed)
        {
            return new AttemptSubmissionResult(
                AttemptSubmissionStatus.RejectedByAntiCheat,
                AntiCheatFailure: antiCheatResult.Failure);
        }

        var regeneratedHearts = heartsService.Regenerate(context.Hearts, nowUtc);
        if (regeneratedHearts.Hearts == 0)
        {
            return new AttemptSubmissionResult(
                AttemptSubmissionStatus.OutOfHearts,
                Hearts: regeneratedHearts);
        }

        var answerResult = answerValidation.Validate(context.Question, command.Answer);
        var heartLoss = answerResult.IsCorrect
            ? new HeartLossResult(regeneratedHearts, false)
            : heartsService.LoseHeart(context.Hearts, nowUtc);
        var nextCorrectStreak = answerResult.IsCorrect
            ? checked(context.ConsecutiveCorrectAnswers + 1)
            : 0;
        var experienceAwarded = answerResult.IsCorrect
            ? xpService.CalculateCorrectAnswerXp(context.Question.Difficulty, context.ConsecutiveCorrectAnswers)
            : 0;
        var nextDifficulty = adaptiveDifficulty.RecordAnswer(context.AdaptiveDifficulty, answerResult.IsCorrect);
        var shouldScheduleReview = !answerResult.IsCorrect || context.IsReviewDue;
        var reviewInterval = shouldScheduleReview
            ? spacedRepetition.GetNextIntervalDays(context.CurrentReviewIntervalDays, answerResult.IsCorrect)
            : 0;
        var reviewDueAtUtc = shouldScheduleReview ? nowUtc.AddDays(reviewInterval) : (DateTime?)null;
        var elapsedMilliseconds = (int)Math.Min(
            int.MaxValue,
            Math.Ceiling((nowUtc - context.ServerStartedAtUtc).TotalMilliseconds));

        var attempt = new QuestionAttempt
        {
            Id = Guid.NewGuid(),
            UserId = command.UserId,
            QuestionId = command.QuestionId,
            QuestionSessionId = context.QuestionSessionId,
            SelectedAnswerOptionId = command.Answer.SelectedAnswerOptionId,
            SubmittedAnswer = command.Answer.Answer,
            IsCorrect = answerResult.IsCorrect,
            DurationMilliseconds = elapsedMilliseconds,
            ExperienceAwarded = experienceAwarded,
            StartedAtUtc = context.ServerStartedAtUtc,
            AnsweredAtUtc = nowUtc,
            ReviewDueAtUtc = reviewDueAtUtc,
            ReviewIntervalDays = reviewInterval,
            CreatedAtUtc = nowUtc
        };

        var recorded = await repository.RecordAtomicallyAsync(
            context,
            attempt,
            heartLoss.State,
            nextCorrectStreak,
            nextDifficulty,
            cancellationToken);
        if (!recorded)
        {
            return new AttemptSubmissionResult(AttemptSubmissionStatus.StateChanged);
        }

        return new AttemptSubmissionResult(
            AttemptSubmissionStatus.Accepted,
            answerResult.IsCorrect,
            experienceAwarded,
            heartLoss.State,
            nextDifficulty.Difficulty,
            reviewDueAtUtc);
    }
}
