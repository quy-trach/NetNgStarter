using NetNgStarter.Application.Security.Accounts.DTOs;
using NetNgStarter.Application.Security.Accounts.Services;

namespace NetNgStarter.Application.Security.Accounts.Queries;

public sealed record GetAccountByIdQuery(long AppUserId) : IRequest<AccountDetailDto?>;

public sealed class GetAccountByIdHandler(IAccountManagementStore store)
    : IRequestHandler<GetAccountByIdQuery, AccountDetailDto?>
{
    public Task<AccountDetailDto?> Handle(
        GetAccountByIdQuery request,
        CancellationToken cancellationToken) =>
        store.GetAccountByIdAsync(request.AppUserId, cancellationToken);
}
