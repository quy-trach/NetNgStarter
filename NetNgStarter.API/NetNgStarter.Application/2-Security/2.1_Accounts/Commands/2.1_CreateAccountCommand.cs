using NetNgStarter.Application.Accounts.Services;
using NetNgStarter.Application.Security.Accounts.DTOs;
using NetNgStarter.Application.Security.Accounts.Services;

namespace NetNgStarter.Application.Security.Accounts.Commands;

public sealed record CreateAccountCommand(CreateAccountDto Account, long ActorUserId)
    : IRequest<AccountMutationResult>;

public sealed class CreateAccountHandler(
    IAccountManagementStore store,
    IPasswordHashService passwordHashService)
    : IRequestHandler<CreateAccountCommand, AccountMutationResult>
{
    public Task<AccountMutationResult> Handle(
        CreateAccountCommand request,
        CancellationToken cancellationToken)
    {
        var passwordHash = passwordHashService.Hash(request.Account.Password);
        return store.CreateAccountAsync(
            request.Account,
            passwordHash,
            request.ActorUserId,
            cancellationToken);
    }
}
