using LearnRealm.Application.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LearnRealm.Api.Controllers;

[ApiController]
[Authorize(Roles = "Student")]
[Route("api/duels")]
public sealed class DuelsController(IDuelService duels) : ControllerBase
{
    [HttpPost]
    [EnableRateLimiting("game-actions")]
    [ProducesResponseType(typeof(DuelSummary), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<DuelSummary>> Create(
        DuelCreateCommand command,
        CancellationToken cancellationToken)
    {
        if (!CurrentUser.TryGetId(User, out var userId))
        {
            return Unauthorized();
        }

        if (command.OpponentUserId == userId)
        {
            return BadRequest(new ProblemDetails { Title = "A student cannot duel themselves." });
        }

        var duel = await duels.CreateAsync(userId, command.OpponentUserId, cancellationToken);
        return duel is null
            ? NotFound()
            : CreatedAtAction(nameof(Get), new { duelId = duel.Id }, duel);
    }

    [HttpGet("{duelId:guid}")]
    [ProducesResponseType(typeof(DuelSummary), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DuelSummary>> Get(Guid duelId, CancellationToken cancellationToken)
    {
        if (!CurrentUser.TryGetId(User, out var userId))
        {
            return Unauthorized();
        }

        var duel = await duels.GetAsync(userId, duelId, cancellationToken);
        return duel is null ? NotFound() : Ok(duel);
    }
}
