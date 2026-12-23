using NetNgStarter.Application.Security.Accounts.DTOs;
using NetNgStarter.Application.Security.Accounts.Services;

namespace NetNgStarter.Application.Security.Accounts.Queries;

public sealed record GetAssignableRolesQuery : IRequest<IReadOnlyList<AccountRoleDto>>;

public sealed class GetAssignableRolesHandler(IAccountManagementStore store)
    : IRequestHandler<GetAssignableRolesQuery, IReadOnlyList<AccountRoleDto>>
{
    public Task<IReadOnlyList<AccountRoleDto>> Handle(
        GetAssignableRolesQuery request,
        CancellationToken cancellationToken) =>
        store.GetAssignableRolesAsync(cancellationToken);
}
