using NetNgStarter.Application.Security.Accounts.DTOs;

namespace NetNgStarter.Application.Security.Accounts.Services;

public interface IAccountManagementStore
{
    Task<bool> IsSystemAdministratorAsync(long appUserId, CancellationToken cancellationToken);

    Task<IReadOnlyList<AccountSummaryDto>> GetAccountsAsync(CancellationToken cancellationToken);

    Task<AccountDetailDto?> GetAccountByIdAsync(long appUserId, CancellationToken cancellationToken);

    Task<IReadOnlyList<AccountRoleDto>> GetAssignableRolesAsync(CancellationToken cancellationToken);

    Task<AccountMutationResult> CreateAccountAsync(
        CreateAccountDto request,
        string passwordHash,
        long actorUserId,
        CancellationToken cancellationToken);

    Task<AccountMutationResult> UpdateAccountAsync(
        long appUserId,
        UpdateAccountDto request,
        string? passwordHash,
        long actorUserId,
        CancellationToken cancellationToken);

    Task<UserAuthorizationResponseDto?> GetUserAuthorizationsAsync(long appUserId, CancellationToken cancellationToken);

    Task<AuthorizeUserResult> AuthorizeUserAsync(
        long appUserId,
        IReadOnlyList<int> functionIds,
        IReadOnlyList<string>? actions,
        long actorUserId,
        CancellationToken cancellationToken);

    Task<UserEffectivePermissionsDto> GetUserEffectivePermissionsAsync(
        long appUserId,
        CancellationToken cancellationToken);
}
