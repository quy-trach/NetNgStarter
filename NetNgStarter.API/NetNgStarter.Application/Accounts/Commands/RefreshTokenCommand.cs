using NetNgStarter.Application.Accounts.DTOs;
using NetNgStarter.Application.Accounts.Services;

namespace NetNgStarter.Application.Accounts.Commands;

public sealed record RefreshTokenCommand(
    string RefreshToken,
    string? IpAddress = null,
    string? UserAgent = null)
    : IRequest<LoginResponse?>;

public sealed class RefreshTokenHandler(
    IAccessTokenService accessTokenService,
    IRefreshTokenService refreshTokenService,
    IRefreshTokenStore refreshTokenStore)
    : IRequestHandler<RefreshTokenCommand, LoginResponse?>
{
    public async Task<LoginResponse?> Handle(
        RefreshTokenCommand request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            return null;
        }

        var currentTokenHash = refreshTokenService.ComputeHash(request.RefreshToken.Trim());
        var newRawRefreshToken = refreshTokenService.GenerateRawToken();
        var newRefreshTokenHash = refreshTokenService.ComputeHash(newRawRefreshToken);
        var newRefreshTokenExpiresAtUtc = DateTime.UtcNow.Add(refreshTokenService.Lifetime);

        var rotationResult = await refreshTokenStore.RotateAsync(
            currentTokenHash,
            newRefreshTokenHash,
            newRefreshTokenExpiresAtUtc,
            request.IpAddress,
            request.UserAgent,
            cancellationToken);

        if (rotationResult.Status != RefreshTokenRotationStatus.Success)
        {
            return null;
        }

        var accessToken = accessTokenService.Create(
            rotationResult.AppUserId,
            rotationResult.Username,
            rotationResult.DisplayName);

        return new LoginResponse(
            accessToken.AccessToken,
            accessToken.ExpiresAtUtc,
            newRawRefreshToken,
            newRefreshTokenExpiresAtUtc,
            rotationResult.Username,
            rotationResult.DisplayName);
    }
}
