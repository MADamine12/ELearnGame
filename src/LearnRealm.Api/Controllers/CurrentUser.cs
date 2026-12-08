using System.Security.Claims;

namespace LearnRealm.Api.Controllers;

internal static class CurrentUser
{
    public static bool TryGetId(ClaimsPrincipal principal, out Guid userId)
    {
        var claim = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? principal.FindFirst("sub")?.Value;
        return Guid.TryParse(claim, out userId);
    }
}
