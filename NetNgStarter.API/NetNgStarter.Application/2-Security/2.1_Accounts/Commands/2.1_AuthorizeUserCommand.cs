using NetNgStarter.Application.Security.Accounts.DTOs;
using NetNgStarter.Application.Security.Accounts.Services;

namespace NetNgStarter.Application.Security.Accounts.Commands;

public sealed record AuthorizeUserCommand(
    long AppUserId,
    IReadOnlyList<int> FunctionIds,
    IReadOnlyList<string>? Actions,
    long ActorUserId) : IRequest<AuthorizeUserResult>;

public sealed class AuthorizeUserHandler(IAccountManagementStore store)
    : IRequestHandler<AuthorizeUserCommand, AuthorizeUserResult>
{
    public Task<AuthorizeUserResult> Handle(
        AuthorizeUserCommand request,
        CancellationToken cancellationToken) =>
        store.AuthorizeUserAsync(
            request.AppUserId,
            request.FunctionIds,
            request.Actions,
            request.ActorUserId,
            cancellationToken);
}
