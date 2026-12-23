namespace NetNgStarter.Application.Security.Accounts.DTOs;

public sealed record CreateAccountDto(
    string Username,
    string DisplayName,
    string Password,
    IReadOnlyList<int> RoleIds);
