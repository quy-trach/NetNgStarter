using System.Security.Claims;
using NetNgStarter.Application.Security.Permissions;

namespace NetNgStarter.Api.Endpoints.Security.Shared;

public static class SecurityEndpointExtensions
{
    public static long GetAccountId(this ClaimsPrincipal user) =>
        long.Parse(user.FindFirstValue("account_id")!);

    public static long? TryGetAccountId(this ClaimsPrincipal user)
    {
        var idClaim = user.FindFirstValue("account_id");
        return long.TryParse(idClaim, out var id) ? id : null;
    }

    public static Task<bool> HasPermissionAsync(
        this IMediator mediator,
        long userId,
        string functionCode,
        PermissionAction action,
        CancellationToken ct = default) =>
        mediator.Send(new CheckUserPermissionQuery(userId, functionCode, action), ct);
}