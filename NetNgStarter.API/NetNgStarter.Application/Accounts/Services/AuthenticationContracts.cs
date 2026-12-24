using NetNgStarter.Application.Accounts.DTOs;

namespace NetNgStarter.Application.Accounts.Services;

public interface IAccountAuthenticationStore
{
    Task<LoginUser?> FindLoginUserAsync(
        string username,
        CancellationToken cancellationToken);

    Task<LoginUser?> FindLoginUserByIdAsync(
        long appUserId,
        CancellationToken cancellationToken);

    Task<bool> UpdatePasswordHashAsync(
        long appUserId,
        string newPasswordHash,
        long actorUserId,
        CancellationToken cancellationToken);

    Task<bool> IsActiveUserAsync(
        long appUserId,
        CancellationToken cancellationToken);
}

public interface IPasswordHashService
{
    string Hash(string password);

    bool Verify(string passwordHash, string password);
}

public interface IAccessTokenService
{
    (string AccessToken, DateTime ExpiresAtUtc) Create(
        long appUserId,
        string username,
        string displayName);
}

public interface IRefreshTokenService
{
    TimeSpan Lifetime { get; }

    string GenerateRawToken();

    string ComputeHash(string rawToken);
}

public interface IRefreshTokenStore
{
    Task StoreAsync(
        long appUserId,
        string tokenHash,
        Guid familyId,
        DateTime expiresAtUtc,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken);

    Task<RefreshTokenRotationResult> RotateAsync(
        string currentTokenHash,
        string newTokenHash,
        DateTime newExpiresAtUtc,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken);

    Task RevokeByTokenHashAsync(
        string tokenHash,
        string reason,
        CancellationToken cancellationToken);

    Task RevokeAllForUserAsync(
        long appUserId,
        string reason,
        CancellationToken cancellationToken);
}
