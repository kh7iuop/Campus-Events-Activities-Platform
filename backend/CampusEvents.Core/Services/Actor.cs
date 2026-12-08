using System.Security.Claims;
using CampusEvents.Core.Models;

namespace CampusEvents.Core.Services;

/// <summary>
/// The person doing the action, as the services see them. The services never touch
/// HttpContext; the controller reads the cookie once and passes an Actor in.
/// </summary>
public record Actor(int UserId, string Role)
{
    public bool IsAdmin => Role == RoleNames.Admin;

    /// <summary>Reads the id and the role out of the signed-in cookie. Null when nobody is signed in.</summary>
    public static Actor? FromPrincipal(ClaimsPrincipal principal)
    {
        if (principal.Identity?.IsAuthenticated != true) return null;

        var id = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        var role = principal.FindFirstValue(ClaimTypes.Role);

        return int.TryParse(id, out var userId) && role != null ? new Actor(userId, role) : null;
    }
}
