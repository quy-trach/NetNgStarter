namespace NetNgStarter.Application.Accounts.DTOs;

public sealed record LoginResponse(
    string AccessToken,
    DateTime ExpiresAtUtc,
    string Username,
    string DisplayName);

public sealed record LoginUser(
    long AppUserId,
    string Username,
    string PasswordHash,
    string DisplayName,
    bool IsActive);
