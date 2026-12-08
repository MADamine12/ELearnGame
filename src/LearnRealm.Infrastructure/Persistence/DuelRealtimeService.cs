using System.Data;
using LearnRealm.Application.Abstractions;
using LearnRealm.Application.Models;
using LearnRealm.Domain.Entities;
using LearnRealm.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace LearnRealm.Infrastructure.Persistence;

public sealed class DuelActionRejectedException(string message) : Exception(message)
{
}

public sealed class DuelRealtimeService(
    LearnRealmDbContext dbContext,
    IAnswerValidationService answerValidation,
    IAntiCheatService antiCheat,
    IDuelScoringService scoring,
    TimeProvider timeProvider) : IDuelRealtimeService
{
    public async Task<DuelJoinResult?> JoinAsync(
        Guid userId,
        Guid duelId,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);
        var duel = await LoadDuelAsync(duelId, cancellationToken);
        if (duel is null || !IsParticipant(duel, userId))
        {
            return null;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var startedNow = false;
        if (duel.Status == DuelStatus.Waiting)
        {
            if (duel.PlayerOneId == userId)
            {
                duel.PlayerOneJoinedAtUtc ??= now;
            }
            else
            {
                duel.PlayerTwoJoinedAtUtc ??= now;
            }

            if (duel.PlayerOneJoinedAtUtc is not null && duel.PlayerTwoJoinedAtUtc is not null)
            {
                duel.Status = DuelStatus.InProgress;
                duel.StartedAtUtc = now;
                StartRound(duel.Rounds.OrderBy(round => round.RoundNumber).First(), now);
                startedNow = true;
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        var currentRound = duel.Status == DuelStatus.InProgress ? GetCurrentRound(duel) : null;
        return new DuelJoinResult(
            ToSummary(duel),
            startedNow,
            currentRound is null ? null : ToQuestion(currentRound));
    }

    public async Task<DuelAnswerResult?> SubmitAnswerAsync(
        Guid userId,
        Guid duelId,
        int roundNumber,
        QuestionAnswerSubmission answer,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(answer);
        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);
        var duel = await LoadDuelAsync(duelId, cancellationToken);
        if (duel is null || !IsParticipant(duel, userId))
        {
            return null;
        }

        if (duel.Status != DuelStatus.InProgress)
        {
            throw new DuelActionRejectedException("The duel is not accepting answers.");
        }

        var round = GetCurrentRound(duel);
        if (round is null || round.RoundNumber != roundNumber || round.StartedAtUtc is null || round.DeadlineAtUtc is null)
        {
            throw new DuelActionRejectedException("The submitted round is not current.");
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        if (now >= round.DeadlineAtUtc.Value)
        {
            MarkUnansweredPlayersWrong(round);
            var expiredResult = CompleteRound(duel, round, now, Guid.Empty, null, 0);
            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return expiredResult;
        }

        if (HasAnswered(round, duel, userId))
        {
            throw new DuelActionRejectedException("This player has already answered the round.");
        }

        var attemptsInCurrentMinute = await GetRecentAnswerCountAsync(userId, now, cancellationToken);
        var antiCheatResult = antiCheat.ValidateAttempt(
            round.StartedAtUtc.Value,
            now,
            now,
            round.Question.TimeLimitSeconds,
            attemptsInCurrentMinute);
        if (!antiCheatResult.IsAllowed)
        {
            throw new DuelActionRejectedException($"The answer was rejected: {antiCheatResult.Failure}.");
        }

        var isCorrect = answerValidation.Validate(round.Question, answer).IsCorrect;
        var responseMilliseconds = (int)Math.Clamp(
            Math.Ceiling((now - round.StartedAtUtc.Value).TotalMilliseconds),
            0,
            int.MaxValue);
        var points = scoring.CalculateScore(isCorrect, responseMilliseconds);
        RecordPlayerAnswer(duel, round, userId, isCorrect, responseMilliseconds, now, points);

        var roundCompleted = IsAnswered(round);
        var result = roundCompleted
            ? CompleteRound(duel, round, now, userId, isCorrect, points)
            : CreateAnswerResult(duel, round, userId, isCorrect, points, false, null);

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public async Task<IReadOnlyList<DuelAnswerResult>> AdvanceExpiredRoundsAsync(CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var expiredDuelIds = await dbContext.Duels.AsNoTracking()
            .Where(duel => duel.Status == DuelStatus.InProgress &&
                           duel.Rounds.Any(round =>
                               round.DeadlineAtUtc <= now &&
                               (round.PlayerOneWasCorrect == null || round.PlayerTwoWasCorrect == null)))
            .Select(duel => duel.Id)
            .ToListAsync(cancellationToken);

        var results = new List<DuelAnswerResult>();
        foreach (var duelId in expiredDuelIds)
        {
            var result = await ExpireDuelRoundAsync(duelId, now, cancellationToken);
            if (result is not null)
            {
                results.Add(result);
            }
        }

        return results;
    }

    private async Task<DuelAnswerResult?> ExpireDuelRoundAsync(
        Guid duelId,
        DateTime now,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);
        var duel = await LoadDuelAsync(duelId, cancellationToken);
        if (duel is null || duel.Status != DuelStatus.InProgress)
        {
            return null;
        }

        var round = GetCurrentRound(duel);
        if (round?.DeadlineAtUtc is null || round.DeadlineAtUtc > now)
        {
            return null;
        }

        MarkUnansweredPlayersWrong(round);
        var result = CompleteRound(duel, round, now, Guid.Empty, false, 0);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    private async Task<Duel?> LoadDuelAsync(Guid duelId, CancellationToken cancellationToken) =>
        await dbContext.Duels
            .Include(duel => duel.Rounds)
                .ThenInclude(round => round.Question)
                    .ThenInclude(question => question.AnswerOptions)
            .SingleOrDefaultAsync(duel => duel.Id == duelId, cancellationToken);

    private async Task<int> GetRecentAnswerCountAsync(
        Guid userId,
        DateTime nowUtc,
        CancellationToken cancellationToken)
    {
        var cutoff = nowUtc.AddMinutes(-1);
        return await dbContext.DuelRounds
            .Where(round =>
                (round.Duel.PlayerOneId == userId && round.PlayerOneAnsweredAtUtc >= cutoff) ||
                (round.Duel.PlayerTwoId == userId && round.PlayerTwoAnsweredAtUtc >= cutoff))
            .CountAsync(cancellationToken);
    }

    private static DuelRound? GetCurrentRound(Duel duel) =>
        duel.Rounds
            .OrderBy(round => round.RoundNumber)
            .FirstOrDefault(round => !IsAnswered(round));

    private static bool IsAnswered(DuelRound round) =>
        round.PlayerOneWasCorrect is not null && round.PlayerTwoWasCorrect is not null;

    private static bool IsParticipant(Duel duel, Guid userId) =>
        duel.PlayerOneId == userId || duel.PlayerTwoId == userId;

    private static bool HasAnswered(DuelRound round, Duel duel, Guid userId) =>
        duel.PlayerOneId == userId
            ? round.PlayerOneWasCorrect is not null
            : round.PlayerTwoWasCorrect is not null;

    private static void StartRound(DuelRound round, DateTime nowUtc)
    {
        round.StartedAtUtc = nowUtc;
        round.DeadlineAtUtc = nowUtc.AddSeconds(round.Question.TimeLimitSeconds);
    }

    private static DuelQuestionForClient ToQuestion(DuelRound round) =>
        new(
            round.RoundNumber,
            round.QuestionId,
            round.Question.Prompt,
            round.Question.Type,
            round.Question.TimeLimitSeconds,
            round.DeadlineAtUtc!.Value,
            round.Question.AnswerOptions
                .OrderBy(option => option.SortOrder)
                .Select(option => new AnswerOptionForStudent(option.Id, option.Text, option.SortOrder))
                .ToArray());

    private static void MarkUnansweredPlayersWrong(DuelRound round)
    {
        var responseMilliseconds = (int)Math.Min(int.MaxValue, (long)round.Question.TimeLimitSeconds * 1000);
        var answeredAt = round.DeadlineAtUtc
            ?? throw new InvalidOperationException("An active duel round must have a deadline.");
        if (round.PlayerOneWasCorrect is null)
        {
            round.PlayerOneWasCorrect = false;
            round.PlayerOneResponseMilliseconds = responseMilliseconds;
            round.PlayerOneAnsweredAtUtc = answeredAt;
        }

        if (round.PlayerTwoWasCorrect is null)
        {
            round.PlayerTwoWasCorrect = false;
            round.PlayerTwoResponseMilliseconds = responseMilliseconds;
            round.PlayerTwoAnsweredAtUtc = answeredAt;
        }
    }

    private void RecordPlayerAnswer(
        Duel duel,
        DuelRound round,
        Guid userId,
        bool isCorrect,
        int responseMilliseconds,
        DateTime answeredAtUtc,
        int points)
    {
        if (duel.PlayerOneId == userId)
        {
            round.PlayerOneWasCorrect = isCorrect;
            round.PlayerOneResponseMilliseconds = responseMilliseconds;
            round.PlayerOneAnsweredAtUtc = answeredAtUtc;
            duel.PlayerOneScore = checked(duel.PlayerOneScore + points);
        }
        else
        {
            round.PlayerTwoWasCorrect = isCorrect;
            round.PlayerTwoResponseMilliseconds = responseMilliseconds;
            round.PlayerTwoAnsweredAtUtc = answeredAtUtc;
            duel.PlayerTwoScore = checked(duel.PlayerTwoScore + points);
        }
    }

    private DuelAnswerResult CompleteRound(
        Duel duel,
        DuelRound round,
        DateTime nowUtc,
        Guid answeringPlayerId,
        bool? isCorrect,
        int pointsAwarded)
    {
        var nextRound = duel.Rounds
            .Where(candidate => candidate.RoundNumber > round.RoundNumber)
            .OrderBy(candidate => candidate.RoundNumber)
            .FirstOrDefault();
        if (nextRound is null)
        {
            duel.Status = DuelStatus.Completed;
            duel.CompletedAtUtc = nowUtc;
            duel.WinnerId = duel.PlayerOneScore == duel.PlayerTwoScore
                ? null
                : duel.PlayerOneScore > duel.PlayerTwoScore ? duel.PlayerOneId : duel.PlayerTwoId;
        }
        else
        {
            StartRound(nextRound, nowUtc);
        }

        return CreateAnswerResult(duel, round, answeringPlayerId, isCorrect, pointsAwarded, true, nextRound);
    }

    private static DuelAnswerResult CreateAnswerResult(
        Duel duel,
        DuelRound round,
        Guid answeringPlayerId,
        bool? isCorrect,
        int pointsAwarded,
        bool roundCompleted,
        DuelRound? nextRound) =>
        new(
            duel.Id,
            round.RoundNumber,
            answeringPlayerId,
            isCorrect,
            pointsAwarded,
            duel.PlayerOneScore,
            duel.PlayerTwoScore,
            roundCompleted,
            duel.Status,
            duel.WinnerId,
            nextRound is null ? null : ToQuestion(nextRound));

    private static DuelSummary ToSummary(Duel duel) =>
        new(duel.Id, duel.PlayerOneId, duel.PlayerTwoId, duel.Status, duel.Rounds.Count);
}
