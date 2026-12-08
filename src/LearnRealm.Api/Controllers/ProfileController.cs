using LearnRealm.Application.Abstractions;
using LearnRealm.Application.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LearnRealm.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/profile")]
public sealed class ProfileController(IPlayerProgressService progressService) : ControllerBase
{
    [HttpGet("me")]
    [ProducesResponseType(typeof(PlayerProgressSummary), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<PlayerProgressSummary>> GetMyProgress(CancellationToken cancellationToken)
    {
        if (!CurrentUser.TryGetId(User, out var userId))
        {
            return Unauthorized();
        }

        var progress = await progressService.GetAsync(userId, cancellationToken);
        return progress is null ? NotFound() : Ok(progress);
    }
}
