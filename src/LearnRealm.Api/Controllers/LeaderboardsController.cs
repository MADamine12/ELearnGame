using LearnRealm.Application.Abstractions;
using LearnRealm.Application.Models;
using LearnRealm.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LearnRealm.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/leaderboards")]
public sealed class LeaderboardsController(ILeaderboardService leaderboards, TimeProvider timeProvider) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<LeaderboardRow>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LeaderboardRow>>> Get(
        [FromQuery] LeaderboardPeriod period = LeaderboardPeriod.Weekly,
        [FromQuery] Guid? classId = null,
        [FromQuery] bool friendsOnly = false,
        [FromQuery] int limit = 50,
        CancellationToken cancellationToken = default)
    {
        if (!CurrentUser.TryGetId(User, out var userId))
        {
            return Unauthorized();
        }
        if (!Enum.IsDefined(period))
        {
            return BadRequest(new ProblemDetails { Title = "Invalid leaderboard period.", Status = StatusCodes.Status400BadRequest });
        }

        var today = DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);
        var startDate = period == LeaderboardPeriod.Weekly
            ? today.AddDays(-(((int)today.DayOfWeek + 6) % 7))
            : new DateOnly(1, 1, 1);
        if (limit is < 1 or > 100)
        {
            return BadRequest(new ProblemDetails { Title = "Leaderboard limit must be between 1 and 100.", Status = StatusCodes.Status400BadRequest });
        }

        var query = new LeaderboardQuery(period, startDate, classId, Limit: limit, ViewerUserId: userId, FriendsOnly: friendsOnly);
        return Ok(await leaderboards.GetAsync(query, cancellationToken));
    }
}
