using NetNgStarter.Application.Security.Accounts.DTOs;
using NetNgStarter.Application.Security.Accounts.Services;

namespace NetNgStarter.Application.Security.Accounts.Queries;

public sealed record GetUserEffectivePermissionsQuery(long AppUserId) : IRequest<UserEffectivePermissionsDto>;

public sealed class GetUserEffectivePermissionsHandler(IAccountManagementStore store)
    : IRequestHandler<GetUserEffectivePermissionsQuery, UserEffectivePermissionsDto>
{
    public Task<UserEffectivePermissionsDto> Handle(
        GetUserEffectivePermissionsQuery request,
        CancellationToken cancellationToken) =>
        store.GetUserEffectivePermissionsAsync(request.AppUserId, cancellationToken);
}
