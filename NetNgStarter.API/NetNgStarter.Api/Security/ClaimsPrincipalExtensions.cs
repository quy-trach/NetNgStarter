using System.Security.Claims;

namespace NetNgStarter.Api.Security;

public static class ClaimsPrincipalExtensions
{
    public static long GetAppUserId(this ClaimsPrincipal principal)
    {
        var accountId = principal.FindFirstValue("account_id");
        return long.TryParse(accountId, out var appUserId)
            ? appUserId
            : throw new InvalidOperationException("The authenticated token has no valid account identifier.");
    }
}
