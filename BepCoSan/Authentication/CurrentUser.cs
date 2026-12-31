using System.Security.Claims;

namespace BepCoSan.Authentication;

public static class CurrentUser
{
    public static Guid? GetUserId(this ClaimsPrincipal principal)
    {
        var claim = principal.FindFirstValue("sub") ?? principal.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(claim, out var id) && id != Guid.Empty ? id : null;
    }
}
