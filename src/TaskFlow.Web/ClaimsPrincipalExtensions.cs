using System.Security.Claims;
using TaskFlow.Application;

namespace TaskFlow.Web;

internal static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// Resolves the current user id from the validated JWT's <c>sub</c> claim, which the
    /// JwtBearer handler's default inbound mapping surfaces as ClaimTypes.NameIdentifier
    /// (contracts.md, JWT token shape).
    /// </summary>
    public static Guid GetUserId(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? principal.FindFirstValue("sub");

        if (!Guid.TryParse(value, out var userId))
        {
            // Only tokens signed with our key reach here, so a missing or non-Guid sub
            // is a token we never minted: unauthenticated, not a server error.
            throw new UnauthorizedException("Invalid authentication token.");
        }

        return userId;
    }
}
