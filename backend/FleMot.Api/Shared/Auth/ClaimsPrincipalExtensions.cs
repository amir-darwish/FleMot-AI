using System.Security.Claims;

namespace FleMot.Api.Shared.Auth;

public static class ClaimsPrincipalExtensions
{
    // JwtBearer maps the Firebase "sub" claim (the uid) to NameIdentifier, because MapInboundClaims is on by default.
    // A missing uid after [Authorize] is a bug in our auth setup, not a client error, so it becomes a 500.
    public static string GetFirebaseUid(this ClaimsPrincipal principal) =>
        principal.FindFirstValue(ClaimTypes.NameIdentifier)
        ?? throw new InvalidOperationException("The authenticated user has no uid claim.");
}
