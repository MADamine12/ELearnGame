using LearnRealm.Application.Models;
using LearnRealm.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LearnRealm.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin")]
public sealed class AdminController(IAdminService adminService) : ControllerBase
{
    [HttpGet("users")]
    [ProducesResponseType(typeof(IReadOnlyList<AdminUserSummary>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<AdminUserSummary>>> GetUsers(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 || page > 1_000_000 || pageSize is < 1 or > 100)
        {
            return BadRequest(new ProblemDetails { Title = "Page must be positive and pageSize must be between 1 and 100." });
        }

        return Ok(await adminService.GetUsersAsync(page, pageSize, cancellationToken));
    }

    [HttpPut("users/{userId:guid}/role")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateUserRole(
        Guid userId,
        UpdateUserRoleCommand command,
        CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(command.Role))
        {
            return BadRequest(new ProblemDetails { Title = "Invalid role." });
        }

        return await adminService.UpdateUserRoleAsync(userId, command.Role, cancellationToken)
            ? NoContent()
            : NotFound();
    }

    [HttpGet("content/pending")]
    [ProducesResponseType(typeof(IReadOnlyList<ContentReviewSummary>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ContentReviewSummary>>> GetPendingContent(CancellationToken cancellationToken) =>
        Ok(await adminService.GetPendingContentAsync(cancellationToken));

    [HttpPost("content/{contentId:guid}/review")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ReviewContent(
        Guid contentId,
        ReviewContentRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.ContentType))
        {
            return BadRequest(new ProblemDetails { Title = "ContentType is required." });
        }

        return await adminService.ReviewContentAsync(
            contentId,
            request.ContentType,
            request.Approve,
            cancellationToken)
            ? NoContent()
            : NotFound();
    }
}

public sealed record ReviewContentRequest(string ContentType, bool Approve);
