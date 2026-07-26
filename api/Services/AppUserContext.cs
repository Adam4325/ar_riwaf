using System.Security.Claims;

namespace AlRiwaf.Api.Services;

public static class AppUserContext
{
    public static bool IsAppUser(ClaimsPrincipal user) =>
        string.Equals(user.FindFirstValue("user_type"), "app", StringComparison.OrdinalIgnoreCase);

    public static int? GetAppUserId(ClaimsPrincipal user)
    {
        if (!IsAppUser(user)) return null;
        var id = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(id, out var v) ? v : null;
    }

    public static string? GetRole(ClaimsPrincipal user) => user.FindFirstValue("role");

    public static int? GetShopId(ClaimsPrincipal user)
    {
        var id = user.FindFirstValue("shop_id");
        return int.TryParse(id, out var v) ? v : null;
    }
}
