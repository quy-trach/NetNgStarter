using NetNgStarter.Application.Accounts.DTOs;
using NetNgStarter.Application.Accounts.Services;

namespace NetNgStarter.Application.Accounts.Commands;

public sealed record LoginCommand(
    string Username,
    string Password,
    string? IpAddress = null,
    string? UserAgent = null)
    : IRequest<LoginResponse?>;

public sealed class LoginHandler(
    IAccountAuthenticationStore accountStore,
    IPasswordHashService passwordHashService,
    IAccessTokenService accessTokenService,
    IRefreshTokenService refreshTokenService,
    IRefreshTokenStore refreshTokenStore)
    : IRequestHandler<LoginCommand, LoginResponse?>
{
    public async Task<LoginResponse?> Handle(
        LoginCommand request,
        CancellationToken cancellationToken)
    {
        var account = await accountStore.FindLoginUserAsync(
            request.Username.Trim(),
            cancellationToken);

        if (account is null ||
            !account.IsActive ||
            !passwordHashService.Verify(account.PasswordHash, request.Password))
        {
            return null;
        }

        var accessToken = accessTokenService.Create(
            account.AppUserId,
            account.Username,
            account.DisplayName);

        var rawRefreshToken = refreshTokenService.GenerateRawToken();
        var refreshTokenHash = refreshTokenService.ComputeHash(rawRefreshToken);
        var refreshTokenExpiresAtUtc = DateTime.UtcNow.Add(refreshTokenService.Lifetime);

        await refreshTokenStore.StoreAsync(
            account.AppUserId,
            refreshTokenHash,
            Guid.NewGuid(),
            refreshTokenExpiresAtUtc,
            request.IpAddress,
            request.UserAgent,
            cancellationToken);

        return new LoginResponse(
            accessToken.AccessToken,
            accessToken.ExpiresAtUtc,
            rawRefreshToken,
            refreshTokenExpiresAtUtc,
            account.Username,
            account.DisplayName);
    }
}
