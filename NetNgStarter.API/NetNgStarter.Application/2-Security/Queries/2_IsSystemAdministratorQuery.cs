using NetNgStarter.Application.Security.Accounts.Services;

namespace NetNgStarter.Application.Security.Queries;

public sealed record IsSystemAdministratorQuery(long AppUserId) : IRequest<bool>;

public sealed class IsSystemAdministratorHandler(IAccountManagementStore store)
    : IRequestHandler<IsSystemAdministratorQuery, bool>
{
    public Task<bool> Handle(IsSystemAdministratorQuery request, CancellationToken cancellationToken) =>
        store.IsSystemAdministratorAsync(request.AppUserId, cancellationToken);
}
