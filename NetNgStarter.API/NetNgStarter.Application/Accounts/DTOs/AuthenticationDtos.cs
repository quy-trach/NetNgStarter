namespace NetNgStarter.Application.Accounts.DTOs;

public sealed record LoginResponse(
    string AccessToken,
    DateTime ExpiresAtUtc,
    string RefreshToken,
    DateTime RefreshTokenExpiresAtUtc,
    string Username,
    string DisplayName);

public sealed record LoginUser(
    long AppUserId,
    string Username,
    string PasswordHash,
    string DisplayName,
    bool IsActive);

public enum RefreshTokenRotationStatus
{
    Success = 1,
    Invalid = 2,
    Expired = 3,
    ReuseDetected = 4,
    AccountInactive = 5
}

public sealed record RefreshTokenRotationResult(
    RefreshTokenRotationStatus Status,
    long AppUserId = 0,
    string Username = "",
    string DisplayName = "");

public sealed record ChangePasswordResult(
    bool Succeeded,
    string? Error = null,
    LoginResponse? Session = null);
