using LearnRealm.Application.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LearnRealm.Api.Controllers;

[ApiController]
[Authorize(Roles = "Teacher,Admin")]
[Route("api/teacher")]
public sealed class TeacherController(ITeacherService teacherService) : ControllerBase
{
    [HttpPost("worlds")]
    [ProducesResponseType(typeof(WorldSummary), StatusCodes.Status201Created)]
    public async Task<ActionResult<WorldSummary>> CreateWorld(
        CreateWorldCommand command,
        CancellationToken cancellationToken)
    {
        if (!CurrentUser.TryGetId(User, out var teacherId))
        {
            return Unauthorized();
        }

        var world = await teacherService.CreateWorldAsync(teacherId, command, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, world);
    }

    [HttpPost("worlds/{worldId:guid}/quests")]
    [ProducesResponseType(typeof(QuestSummary), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<QuestSummary>> CreateQuest(
        Guid worldId,
        CreateQuestCommand command,
        CancellationToken cancellationToken)
    {
        if (!CurrentUser.TryGetId(User, out var teacherId))
        {
            return Unauthorized();
        }

        var quest = await teacherService.CreateQuestAsync(teacherId, worldId, command, cancellationToken);
        return quest is null
            ? NotFound()
            : StatusCode(StatusCodes.Status201Created, quest);
    }

    [HttpPost("quests/{questId:guid}/questions")]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<Guid>> CreateQuestion(
        Guid questId,
        CreateQuestionCommand command,
        CancellationToken cancellationToken)
    {
        if (!CurrentUser.TryGetId(User, out var teacherId))
        {
            return Unauthorized();
        }

        var questionId = await teacherService.CreateQuestionAsync(teacherId, questId, command, cancellationToken);
        return questionId is null
            ? NotFound()
            : StatusCode(StatusCodes.Status201Created, questionId);
    }

    [HttpPost("worlds/{worldId:guid}/questions")]
    [ProducesResponseType(typeof(WorldQuestionCreated), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<WorldQuestionCreated>> CreateWorldQuestion(
        Guid worldId,
        CreateWorldQuestionCommand command,
        CancellationToken cancellationToken)
    {
        if (!CurrentUser.TryGetId(User, out var teacherId))
        {
            return Unauthorized();
        }

        var result = await teacherService.CreateWorldQuestionAsync(teacherId, worldId, command, cancellationToken);
        return result is null ? NotFound() : StatusCode(StatusCodes.Status201Created, result);
    }

    [HttpPost("questions/predict-difficulty")]
    [ProducesResponseType(typeof(DifficultyPrediction), StatusCodes.Status200OK)]
    public async Task<ActionResult<DifficultyPrediction>> PredictDifficulty(
        PredictDifficultyCommand command,
        CancellationToken cancellationToken) =>
        Ok(await teacherService.PredictDifficultyAsync(command, cancellationToken));

    [HttpGet("classes/{classId:guid}/analytics")]
    [ProducesResponseType(typeof(ClassAnalytics), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ClassAnalytics>> GetClassAnalytics(Guid classId, CancellationToken cancellationToken)
    {
        if (!CurrentUser.TryGetId(User, out var teacherId))
        {
            return Unauthorized();
        }

        var analytics = await teacherService.GetClassAnalyticsAsync(teacherId, classId, cancellationToken);
        return analytics is null ? NotFound() : Ok(analytics);
    }
}
