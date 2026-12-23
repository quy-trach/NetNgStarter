using NetNgStarter.Application.Accounts.DTOs;

namespace NetNgStarter.Application.Accounts.Services;

public interface IAccountAuthenticationStore
{
    Task<LoginUser?> FindLoginUserAsync(
        string username,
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
