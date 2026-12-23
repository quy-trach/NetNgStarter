namespace NetNgStarter.Application.Security.Accounts.DTOs;

public sealed record AccountDetailDto(
    long AppUserId,
    string Username,
    string DisplayName,
    bool IsActive,
    IReadOnlyList<int> RoleIds,
    IReadOnlyList<string> RoleNames,
    DateTime CreatedAt,
    string? CreatedBy,
    DateTime? UpdatedAt,
    string? UpdatedBy);
