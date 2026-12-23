namespace NetNgStarter.Application.Security.Accounts.DTOs;

public sealed record UpdateAccountDto(
    string DisplayName,
    bool IsActive,
    IReadOnlyList<int> RoleIds,
    string? NewPassword = null);
