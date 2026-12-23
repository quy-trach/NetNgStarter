using NetNgStarter.Application.Accounts.Services;

namespace NetNgStarter.Application.Accounts.Commands;

public sealed record LogoutCommand(string? RefreshToken) : IRequest<Unit>;

public sealed class LogoutHandler(
    IRefreshTokenService refreshTokenService,
    IRefreshTokenStore refreshTokenStore)
    : IRequestHandler<LogoutCommand, Unit>
{
    public async Task<Unit> Handle(
        LogoutCommand request,
        CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            var tokenHash = refreshTokenService.ComputeHash(request.RefreshToken.Trim());
            await refreshTokenStore.RevokeByTokenHashAsync(tokenHash, "UserLogout", cancellationToken);
        }

        return Unit.Value;
    }
}
