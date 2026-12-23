using NetNgStarter.Application.Security.Accounts.DTOs;
using NetNgStarter.Application.Security.Accounts.Services;

namespace NetNgStarter.Application.Security.Accounts.Queries;

public sealed record GetUserAuthorizationsQuery(long AppUserId) : IRequest<UserAuthorizationResponseDto?>;

public sealed class GetUserAuthorizationsHandler(IAccountManagementStore store)
    : IRequestHandler<GetUserAuthorizationsQuery, UserAuthorizationResponseDto?>
{
    public Task<UserAuthorizationResponseDto?> Handle(
        GetUserAuthorizationsQuery request,
        CancellationToken cancellationToken) =>
        store.GetUserAuthorizationsAsync(request.AppUserId, cancellationToken);
}
