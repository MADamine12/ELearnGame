using LearnRealm.Application.Abstractions;
using LearnRealm.Application.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LearnRealm.Api.Controllers;

[ApiController]
[Authorize(Roles = "Student")]
[EnableRateLimiting("game-actions")]
[Route("api/attempts")]
public sealed class AttemptsController(IQuestionAttemptService questionAttempts) : ControllerBase
{
    [HttpPost("start")]
    [ProducesResponseType(typeof(QuestionStartResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<QuestionStartResponse>> Start(
        StartAttemptRequest request,
        CancellationToken cancellationToken)
    {
        if (!CurrentUser.TryGetId(User, out var userId))
        {
            return Unauthorized();
        }

        var result = await questionAttempts.StartAsync(userId, request.QuestionId, cancellationToken);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPost]
    [ProducesResponseType(typeof(AttemptSubmissionResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(AttemptSubmissionResult), StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AttemptSubmissionResult>> Submit(
        SubmitAttemptRequest request,
        CancellationToken cancellationToken)
    {
        if (!CurrentUser.TryGetId(User, out var userId))
        {
            return Unauthorized();
        }

        var result = await questionAttempts.SubmitAsync(
            new SubmitQuestionAnswerCommand(
                userId,
                request.QuestionId,
                request.SessionId,
                new QuestionAnswerSubmission(request.SelectedAnswerOptionId, request.Answer)),
            cancellationToken);

        return result.Status switch
        {
            AttemptSubmissionStatus.Accepted => Ok(result),
            AttemptSubmissionStatus.StateChanged => Conflict(result),
            AttemptSubmissionStatus.QuestionUnavailable => NotFound(result),
            AttemptSubmissionStatus.OutOfHearts => Conflict(result),
            AttemptSubmissionStatus.RejectedByAntiCheat => BadRequest(result),
            _ => throw new InvalidOperationException($"Unknown attempt status: {result.Status}.")
        };
    }
}

public sealed record StartAttemptRequest(Guid QuestionId);
public sealed record SubmitAttemptRequest(Guid QuestionId, Guid SessionId, Guid? SelectedAnswerOptionId, string? Answer);
