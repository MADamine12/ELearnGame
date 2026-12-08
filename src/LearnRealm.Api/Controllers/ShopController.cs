using LearnRealm.Application.Abstractions;
using LearnRealm.Application.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LearnRealm.Api.Controllers;

[ApiController]
[Authorize(Roles = "Student")]
[Route("api/shop")]
public sealed class ShopController(IShopCatalogService catalog, IShopService shop) : ControllerBase
{
    [HttpGet("items")]
    [ProducesResponseType(typeof(IReadOnlyList<ShopItemSummary>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ShopItemSummary>>> GetItems(CancellationToken cancellationToken) =>
        Ok(await catalog.GetAvailableItemsAsync(cancellationToken));

    [HttpGet("inventory")]
    [ProducesResponseType(typeof(IReadOnlyList<InventoryEntrySummary>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<InventoryEntrySummary>>> GetInventory(CancellationToken cancellationToken)
    {
        if (!CurrentUser.TryGetId(User, out var userId))
        {
            return Unauthorized();
        }

        return Ok(await catalog.GetInventoryAsync(userId, cancellationToken));
    }

    [HttpPost("purchase")]
    [EnableRateLimiting("game-actions")]
    [ProducesResponseType(typeof(ShopPurchaseResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ShopPurchaseResult), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ShopPurchaseResult>> Purchase(
        PurchaseItemRequest request,
        CancellationToken cancellationToken)
    {
        if (!CurrentUser.TryGetId(User, out var userId))
        {
            return Unauthorized();
        }

        var result = await shop.PurchaseAsync(userId, request.ItemId, cancellationToken);
        return result.Status switch
        {
            ShopPurchaseStatus.Purchased => Ok(result),
            ShopPurchaseStatus.ItemUnavailable => NotFound(result),
            ShopPurchaseStatus.InsufficientCoins or ShopPurchaseStatus.PriceChanged => Conflict(result),
            _ => throw new InvalidOperationException($"Unknown purchase status: {result.Status}.")
        };
    }
}

public sealed record PurchaseItemRequest(Guid ItemId);
