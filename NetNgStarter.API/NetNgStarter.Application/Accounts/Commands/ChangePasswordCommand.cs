using NetNgStarter.Application.Accounts.DTOs;
using NetNgStarter.Application.Accounts.Services;

namespace NetNgStarter.Application.Accounts.Commands;

public sealed record ChangePasswordCommand(
    long AppUserId,
    string CurrentPassword,
    string NewPassword,
    string? IpAddress = null,
    string? UserAgent = null)
    : IRequest<ChangePasswordResult>;

public sealed class ChangePasswordHandler(
    IAccountAuthenticationStore accountStore,
    IPasswordHashService passwordHashService,
    IAccessTokenService accessTokenService,
    IRefreshTokenService refreshTokenService,
    IRefreshTokenStore refreshTokenStore)
    : IRequestHandler<ChangePasswordCommand, ChangePasswordResult>
{
    public async Task<ChangePasswordResult> Handle(
        ChangePasswordCommand request,
        CancellationToken cancellationToken)
    {
        var account = await accountStore.FindLoginUserByIdAsync(
            request.AppUserId,
            cancellationToken);

        if (account is null || !account.IsActive)
        {
            return new ChangePasswordResult(false, "security.accounts.messages.notFound");
        }

        if (!passwordHashService.Verify(account.PasswordHash, request.CurrentPassword))
        {
            return new ChangePasswordResult(false, "auth.changePassword.messages.invalidCurrentPassword");
        }

        if (request.CurrentPassword == request.NewPassword)
        {
            return new ChangePasswordResult(false, "auth.changePassword.messages.samePassword");
        }

        var newPasswordHash = passwordHashService.Hash(request.NewPassword);
        var updated = await accountStore.UpdatePasswordHashAsync(
            account.AppUserId,
            newPasswordHash,
            account.AppUserId,
            cancellationToken);

        if (!updated)
        {
            return new ChangePasswordResult(false, "common.errors.saveFailed");
        }

        // Revoke all existing sessions before issuing a fresh token pair for the current session
        await refreshTokenStore.RevokeAllForUserAsync(
            account.AppUserId,
            "PasswordChanged",
            cancellationToken);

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

        return new ChangePasswordResult(
            true,
            Session: new LoginResponse(
                accessToken.AccessToken,
                accessToken.ExpiresAtUtc,
                rawRefreshToken,
                refreshTokenExpiresAtUtc,
                account.Username,
                account.DisplayName));
    }
}
