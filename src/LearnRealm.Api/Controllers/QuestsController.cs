using LearnRealm.Application.Abstractions;
using LearnRealm.Application.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LearnRealm.Api.Controllers;

[ApiController]
[Authorize]
[Route("api")]
public sealed class QuestsController(
    IQuestCatalogService questCatalog,
    IQuestRewardService questRewards) : ControllerBase
{
    [HttpGet("worlds")]
    [ProducesResponseType(typeof(IReadOnlyList<WorldSummary>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<WorldSummary>>> GetWorlds(CancellationToken cancellationToken)
    {
        if (!CurrentUser.TryGetId(User, out var userId))
        {
            return Unauthorized();
        }

        return Ok(await questCatalog.GetWorldsAsync(userId, cancellationToken));
    }

    [HttpGet("worlds/{worldId:guid}/quests")]
    [ProducesResponseType(typeof(IReadOnlyList<QuestSummary>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<QuestSummary>>> GetQuests(
        Guid worldId,
        CancellationToken cancellationToken)
    {
        if (!CurrentUser.TryGetId(User, out var userId))
        {
            return Unauthorized();
        }

        var quests = await questCatalog.GetQuestsAsync(userId, worldId, cancellationToken);
        return quests is null ? NotFound() : Ok(quests);
    }

    [HttpGet("quests/{questId:guid}")]
    [ProducesResponseType(typeof(QuestDetail), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<QuestDetail>> GetQuest(Guid questId, CancellationToken cancellationToken)
    {
        if (!CurrentUser.TryGetId(User, out var userId))
        {
            return Unauthorized();
        }

        var quest = await questCatalog.GetQuestAsync(userId, questId, cancellationToken);
        return quest is null ? NotFound() : Ok(quest);
    }

    [Authorize(Roles = "Student")]
    [HttpPost("quests/{questId:guid}/complete")]
    [ProducesResponseType(typeof(QuestRewardResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(QuestRewardResult), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<QuestRewardResult>> CompleteQuest(Guid questId, CancellationToken cancellationToken)
    {
        if (!CurrentUser.TryGetId(User, out var userId))
        {
            return Unauthorized();
        }

        var result = await questRewards.CompleteQuestAsync(userId, questId, cancellationToken);
        if (!result.QuestExists)
        {
            return NotFound(result);
        }

        return result.Awarded ? Ok(result) : Conflict(result);
    }
}
