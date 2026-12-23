using NetNgStarter.Application.Accounts.Services;

namespace NetNgStarter.Application.Accounts.Commands;

public sealed record RevokeAllSessionsCommand(long AppUserId) : IRequest<Unit>;

public sealed class RevokeAllSessionsHandler(IRefreshTokenStore refreshTokenStore)
    : IRequestHandler<RevokeAllSessionsCommand, Unit>
{
    public async Task<Unit> Handle(
        RevokeAllSessionsCommand request,
        CancellationToken cancellationToken)
    {
        await refreshTokenStore.RevokeAllForUserAsync(
            request.AppUserId,
            "UserRevokeAll",
            cancellationToken);

        return Unit.Value;
    }
}
