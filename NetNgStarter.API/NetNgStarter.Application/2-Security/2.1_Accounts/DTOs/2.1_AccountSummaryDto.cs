namespace NetNgStarter.Application.Security.Accounts.DTOs;

public sealed record AccountSummaryDto(
    long AppUserId,
    string Username,
    string DisplayName,
    bool IsActive,
    IReadOnlyList<string> Roles);
