using NetNgStarter.Application.Accounts.Services;
using NetNgStarter.Application.Security.Accounts.DTOs;
using NetNgStarter.Application.Security.Accounts.Services;

namespace NetNgStarter.Application.Security.Accounts.Commands;

public sealed record UpdateAccountCommand(
    long AppUserId,
    UpdateAccountDto Account,
    long ActorUserId) : IRequest<AccountMutationResult>;

public sealed class UpdateAccountHandler(
    IAccountManagementStore store,
    IPasswordHashService passwordHashService)
    : IRequestHandler<UpdateAccountCommand, AccountMutationResult>
{
    public Task<AccountMutationResult> Handle(
        UpdateAccountCommand request,
        CancellationToken cancellationToken)
    {
        string? passwordHash = !string.IsNullOrWhiteSpace(request.Account.NewPassword)
            ? passwordHashService.Hash(request.Account.NewPassword)
            : null;

        return store.UpdateAccountAsync(
            request.AppUserId,
            request.Account,
            passwordHash,
            request.ActorUserId,
            cancellationToken);
    }
}
