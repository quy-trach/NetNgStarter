using NetNgStarter.Application.Security.Accounts.DTOs;
using NetNgStarter.Application.Security.Accounts.Services;

namespace NetNgStarter.Application.Security.Accounts.Queries;

public sealed record GetAccountsQuery : IRequest<IReadOnlyList<AccountSummaryDto>>;

public sealed class GetAccountsHandler(IAccountManagementStore store)
    : IRequestHandler<GetAccountsQuery, IReadOnlyList<AccountSummaryDto>>
{
    public Task<IReadOnlyList<AccountSummaryDto>> Handle(
        GetAccountsQuery request,
        CancellationToken cancellationToken) =>
        store.GetAccountsAsync(cancellationToken);
}
