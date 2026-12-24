using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using NetNgStarter.Application.Security.Accounts.DTOs;
using NetNgStarter.Application.Security.Accounts.Services;
using NetNgStarter.Domain.Accounts;
using NetNgStarter.Infrastructure.Common.Caching;
using NetNgStarter.Infrastructure.Data;

namespace NetNgStarter.Infrastructure.Security.Accounts;

public sealed class AccountManagementStore(
    NetNgStarterDbContext dbContext,
    SecurityCacheService securityCache)
    : IAccountManagementStore
{
    public Task<bool> IsSystemAdministratorAsync(
        long appUserId,
        CancellationToken cancellationToken) =>
        securityCache.GetOrCreateIsSystemAdminAsync(
            appUserId,
            () => dbContext.UserRoles
                .AsNoTracking()
                .AnyAsync(
                    userRole =>
                        userRole.AppUserId == appUserId &&
                        userRole.AppUser.IsActive &&
                        userRole.Role.IsActive &&
                        userRole.Role.RoleCode == "SYSTEM_ADMIN",
                    cancellationToken));

    public async Task<IReadOnlyList<AccountSummaryDto>> GetAccountsAsync(
        CancellationToken cancellationToken)
    {
        var accounts = await dbContext.AppUsers
            .AsNoTracking()
            .OrderBy(user => user.Username)
            .Select(user => new
            {
                user.AppUserId,
                user.Username,
                user.DisplayName,
                user.IsActive,
                Roles = user.UserRoleAppUsers
                    .Where(userRole => userRole.Role.IsActive)
                    .Select(userRole => userRole.Role.RoleName)
                    .ToList()
            })
            .ToListAsync(cancellationToken);

        return accounts
            .Select(user => new AccountSummaryDto(
                user.AppUserId,
                user.Username,
                user.DisplayName,
                user.IsActive,
                user.Roles))
            .ToArray();
    }

    public async Task<IReadOnlyList<AccountRoleDto>> GetAssignableRolesAsync(
        CancellationToken cancellationToken) =>
        await dbContext.Roles
            .AsNoTracking()
            .Where(role => role.IsActive)
            .OrderBy(role => role.DisplayOrder)
            .ThenBy(role => role.RoleId)
            .Select(role => new AccountRoleDto(role.RoleId, role.RoleCode, role.RoleName))
            .ToListAsync(cancellationToken);

    public async Task<AccountMutationResult> CreateAccountAsync(
        CreateAccountDto request,
        string passwordHash,
        long actorUserId,
        CancellationToken cancellationToken)
    {
        if (await dbContext.AppUsers.AnyAsync(
                account => account.Username == request.Username,
                cancellationToken))
        {
            return new(AccountMutationStatus.Conflict);
        }

        var roleIds = request.RoleIds.Distinct().ToArray();
        if (roleIds.Length == 0 || roleIds.Length != request.RoleIds.Count)
        {
            return new(AccountMutationStatus.InvalidRoles);
        }

        var roles = await dbContext.Roles
            .Where(role => role.IsActive && roleIds.Contains(role.RoleId))
            .ToListAsync(cancellationToken);
        if (roles.Count != roleIds.Length)
        {
            return new(AccountMutationStatus.InvalidRoles);
        }

        var now = DateTime.UtcNow;
        var account = new AppUser
        {
            Username = request.Username,
            DisplayName = request.DisplayName,
            PasswordHash = passwordHash,
            IsActive = true,
            CreatedAt = now,
            CreatedByUserId = actorUserId
        };

        foreach (var role in roles)
        {
            account.UserRoleAppUsers.Add(new UserRole
            {
                RoleId = role.RoleId,
                AssignedAt = now,
                AssignedByUserId = actorUserId
            });
        }

        dbContext.AppUsers.Add(account);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            return new(AccountMutationStatus.Conflict);
        }

        return new(
            AccountMutationStatus.Created,
            new AccountSummaryDto(
                account.AppUserId,
                account.Username,
                account.DisplayName,
                account.IsActive,
                roles.Select(role => role.RoleName).ToArray()));
    }

    public async Task<AccountDetailDto?> GetAccountByIdAsync(
        long appUserId,
        CancellationToken cancellationToken)
    {
        var account = await dbContext.AppUsers
            .AsNoTracking()
            .Where(user => user.AppUserId == appUserId)
            .Select(user => new
            {
                user.AppUserId,
                user.Username,
                user.DisplayName,
                user.IsActive,
                RoleIds = user.UserRoleAppUsers
                    .Where(ur => ur.Role.IsActive)
                    .Select(ur => ur.RoleId)
                    .ToList(),
                RoleNames = user.UserRoleAppUsers
                    .Where(ur => ur.Role.IsActive)
                    .Select(ur => ur.Role.RoleName)
                    .ToList(),
                user.CreatedAt,
                CreatedBy = user.CreatedByUser != null ? user.CreatedByUser.DisplayName : null,
                user.UpdatedAt,
                UpdatedBy = user.UpdatedByUser != null ? user.UpdatedByUser.DisplayName : null
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (account is null)
        {
            return null;
        }

        return new AccountDetailDto(
            account.AppUserId,
            account.Username,
            account.DisplayName,
            account.IsActive,
            account.RoleIds,
            account.RoleNames,
            account.CreatedAt,
            account.CreatedBy,
            account.UpdatedAt,
            account.UpdatedBy);
    }

    public async Task<AccountMutationResult> UpdateAccountAsync(
        long appUserId,
        UpdateAccountDto request,
        string? passwordHash,
        long actorUserId,
        CancellationToken cancellationToken)
    {
        var account = await dbContext.AppUsers
            .Include(u => u.UserRoleAppUsers)
                .ThenInclude(ur => ur.Role)
            .SingleOrDefaultAsync(u => u.AppUserId == appUserId, cancellationToken);

        if (account is null)
        {
            return new(AccountMutationStatus.NotFound, Error: "security.accounts.messages.notFound");
        }

        var roleIds = request.RoleIds.Distinct().ToArray();
        if (roleIds.Length == 0 || roleIds.Length != request.RoleIds.Count)
        {
            return new(AccountMutationStatus.InvalidRoles, Error: "security.accounts.messages.roleRequired");
        }

        var roles = await dbContext.Roles
            .Where(role => role.IsActive && roleIds.Contains(role.RoleId))
            .ToListAsync(cancellationToken);

        if (roles.Count != roleIds.Length)
        {
            return new(AccountMutationStatus.InvalidRoles, Error: "security.accounts.messages.invalidAccount");
        }

        var hadSystemAdminRole = account.UserRoleAppUsers.Any(
            ur => ur.Role != null && ur.Role.IsActive && ur.Role.RoleCode == "SYSTEM_ADMIN");
        var isCurrentAdmin = account.IsActive && hadSystemAdminRole;
        var willHaveSystemAdminRole = roles.Any(r => r.RoleCode == "SYSTEM_ADMIN");

        if (actorUserId == appUserId)
        {
            if (!request.IsActive)
            {
                return new(AccountMutationStatus.Invalid, Error: "security.accounts.messages.cannotDeactivateSelf");
            }

            var currentRoleIds = account.UserRoleAppUsers
                .Where(ur => ur.Role != null && ur.Role.IsActive)
                .Select(ur => ur.RoleId)
                .ToHashSet();

            var newRoleIds = roles.Select(r => r.RoleId).ToHashSet();

            if (!currentRoleIds.SetEquals(newRoleIds))
            {
                return new(AccountMutationStatus.InvalidRoles, Error: "security.accounts.messages.cannotChangeRolesSelf");
            }
        }
        else if (isCurrentAdmin && (!request.IsActive || !roles.Any(r => r.RoleCode == "SYSTEM_ADMIN")))
        {
            var otherActiveAdminExists = await dbContext.UserRoles
                .AsNoTracking()
                .AnyAsync(
                    ur => ur.AppUserId != appUserId &&
                          ur.AppUser.IsActive &&
                          ur.Role.IsActive &&
                          ur.Role.RoleCode == "SYSTEM_ADMIN",
                    cancellationToken);

            if (!otherActiveAdminExists)
            {
                return new(AccountMutationStatus.Invalid, Error: "security.accounts.messages.cannotRemoveLastAdmin");
            }
        }

        var now = DateTime.UtcNow;
        account.DisplayName = request.DisplayName;
        account.IsActive = request.IsActive;
        account.UpdatedAt = now;
        account.UpdatedByUserId = actorUserId;

        if (!string.IsNullOrWhiteSpace(passwordHash))
        {
            account.PasswordHash = passwordHash;
        }

        var existingRoleIds = account.UserRoleAppUsers.Select(ur => ur.RoleId).ToHashSet();
        var toRemove = account.UserRoleAppUsers.Where(ur => !roleIds.Contains(ur.RoleId)).ToList();
        foreach (var userRole in toRemove)
        {
            account.UserRoleAppUsers.Remove(userRole);
            dbContext.UserRoles.Remove(userRole);
        }

        foreach (var role in roles)
        {
            if (!existingRoleIds.Contains(role.RoleId))
            {
                account.UserRoleAppUsers.Add(new UserRole
                {
                    RoleId = role.RoleId,
                    AssignedAt = now,
                    AssignedByUserId = actorUserId
                });
            }
        }

        // When demoting a SYSTEM_ADMIN to non-admin roles, strip stale SECURITY module permissions
        // so the demoted user does not retain ghost admin menu entries that fail with 403.
        if (hadSystemAdminRole && !willHaveSystemAdminRole)
        {
            var securityModuleId = await dbContext.Functions
                .AsNoTracking()
                .Where(f => f.FunctionCode == "SECURITY")
                .Select(f => (int?)f.FunctionId)
                .FirstOrDefaultAsync(cancellationToken);

            if (securityModuleId.HasValue)
            {
                var securityFunctionIds = await dbContext.Functions
                    .AsNoTracking()
                    .Where(f => f.FunctionId == securityModuleId.Value || f.ParentFunctionId == securityModuleId.Value)
                    .Select(f => f.FunctionId)
                    .ToHashSetAsync(cancellationToken);

                var staleSecurityPerms = await dbContext.UserFunctionPermissions
                    .Where(p => p.AppUserId == account.AppUserId && securityFunctionIds.Contains(p.FunctionId))
                    .ToListAsync(cancellationToken);

                if (staleSecurityPerms.Count > 0)
                {
                    dbContext.UserFunctionPermissions.RemoveRange(staleSecurityPerms);
                }
            }
        }

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return new(AccountMutationStatus.Conflict, Error: "security.accounts.messages.concurrencyConflict");
        }

        if (!request.IsActive || !string.IsNullOrWhiteSpace(passwordHash))
        {
            var revokeReason = !request.IsActive ? "AccountDeactivated" : "PasswordChanged";
            await dbContext.RefreshTokens
                .Where(rt => rt.AppUserId == account.AppUserId && rt.RevokedAtUtc == null)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(rt => rt.RevokedAtUtc, now)
                        .SetProperty(rt => rt.RevokedReason, revokeReason),
                    cancellationToken);
        }

        securityCache.InvalidateUser(account.AppUserId);

        return new(
            AccountMutationStatus.Success,
            new AccountSummaryDto(
                account.AppUserId,
                account.Username,
                account.DisplayName,
                account.IsActive,
                roles.Select(role => role.RoleName).ToArray()));
    }

    public async Task<UserAuthorizationResponseDto?> GetUserAuthorizationsAsync(
        long appUserId,
        CancellationToken cancellationToken)
    {
        var account = await dbContext.AppUsers
            .AsNoTracking()
            .Where(u => u.AppUserId == appUserId)
            .Select(u => new { u.AppUserId, u.Username, u.DisplayName })
            .FirstOrDefaultAsync(cancellationToken);

        if (account is null)
        {
            return null;
        }

        var functions = await dbContext.Functions
            .AsNoTracking()
            .Where(f => f.IsActive)
            .OrderBy(f => f.DisplayOrder)
            .ThenBy(f => f.FunctionId)
            .ToListAsync(cancellationToken);

        var hasExplicitPermissions = await dbContext.UserFunctionPermissions
            .AsNoTracking()
            .AnyAsync(p => p.AppUserId == appUserId, cancellationToken);

        var userPermissions = hasExplicitPermissions
            ? await dbContext.UserFunctionPermissions
                .AsNoTracking()
                .Where(p => p.AppUserId == appUserId)
                .Select(p => p.FunctionId)
                .ToHashSetAsync(cancellationToken)
            : null;

        var isUserAdmin = await dbContext.UserRoles
            .AsNoTracking()
            .AnyAsync(
                ur => ur.AppUserId == appUserId &&
                      ur.Role.IsActive &&
                      ur.Role.RoleCode == "SYSTEM_ADMIN",
                cancellationToken);

        var securityModule = functions.FirstOrDefault(f => f.FunctionCode == "SECURITY");
        var securityModuleId = securityModule?.FunctionId ?? -1;

        var rootModules = functions
            .Where(f => f.ParentFunctionId is null || f.FunctionType == "MODULE")
            .OrderBy(f => f.DisplayOrder)
            .ToList();

        var moduleDtos = new List<UserModulePermissionDto>();

        foreach (var mod in rootModules)
        {
            var childFeatures = functions
                .Where(f => f.ParentFunctionId == mod.FunctionId)
                .OrderBy(f => f.DisplayOrder)
                .Select(f => new UserFunctionPermissionItemDto(
                    f.FunctionId,
                    mod.FunctionId,
                    f.FunctionCode,
                    f.NameVi,
                    f.NameEn,
                    f.Route,
                    f.Icon,
                    f.DisplayOrder,
                    hasExplicitPermissions
                        ? userPermissions!.Contains(f.FunctionId)
                        : (isUserAdmin || (f.FunctionId != securityModuleId && f.ParentFunctionId != securityModuleId))))
                .ToList();

            var canViewModule = hasExplicitPermissions
                ? (userPermissions!.Contains(mod.FunctionId) || childFeatures.Any(f => f.CanView))
                : (isUserAdmin || mod.FunctionId != securityModuleId);

            moduleDtos.Add(new UserModulePermissionDto(
                mod.FunctionId,
                mod.FunctionCode,
                mod.NameVi,
                mod.NameEn,
                mod.Icon,
                mod.DisplayOrder,
                canViewModule,
                childFeatures));
        }

        IReadOnlyList<string> actions;
        if (hasExplicitPermissions)
        {
            var userPermsList = await dbContext.UserFunctionPermissions
                .AsNoTracking()
                .Where(p => p.AppUserId == appUserId)
                .ToListAsync(cancellationToken);

            var actList = new List<string>();
            if (userPermsList.Any(p => p.CanView)) actList.Add("VIEW");
            if (userPermsList.Any(p => p.CanCreate)) actList.Add("CREATE");
            if (userPermsList.Any(p => p.CanUpdate)) actList.Add("UPDATE");
            if (userPermsList.Any(p => p.CanDelete)) actList.Add("DELETE");
            if (userPermsList.Any(p => p.CanExport)) actList.Add("EXPORT_EXCEL");
            if (userPermsList.Any(p => p.CanExportPdf)) actList.Add("EXPORT_PDF");
            actions = actList;
        }
        else
        {
            actions = ["VIEW", "CREATE", "UPDATE", "DELETE", "EXPORT_EXCEL", "EXPORT_PDF"];
        }

        return new UserAuthorizationResponseDto(
            account.AppUserId,
            account.Username,
            account.DisplayName,
            actions,
            moduleDtos,
            isUserAdmin);
    }

    public async Task<AuthorizeUserResult> AuthorizeUserAsync(
        long appUserId,
        IReadOnlyList<int> functionIds,
        IReadOnlyList<string>? actions,
        long actorUserId,
        CancellationToken cancellationToken)
    {
        var account = await dbContext.AppUsers
            .Include(u => u.UserRoleAppUsers)
                .ThenInclude(ur => ur.Role)
            .Include(u => u.UserFunctionPermissions)
            .FirstOrDefaultAsync(u => u.AppUserId == appUserId, cancellationToken);

        if (account is null)
        {
            return new AuthorizeUserResult(false, "AccountNotFound");
        }

        var hasSystemAdminRole = account.UserRoleAppUsers.Any(
            ur => ur.Role != null && ur.Role.IsActive && ur.Role.RoleCode == "SYSTEM_ADMIN");

        var distinctFunctionIds = functionIds.Distinct().ToHashSet();

        var validFunctions = await dbContext.Functions
            .Where(f => f.IsActive && distinctFunctionIds.Contains(f.FunctionId))
            .Select(f => f.FunctionId)
            .ToHashSetAsync(cancellationToken);

        var actionSet = (actions ?? ["VIEW", "CREATE", "UPDATE", "DELETE", "EXPORT_EXCEL", "EXPORT_PDF"])
            .Where(a => !string.IsNullOrWhiteSpace(a))
            .Select(a => a.Trim().ToUpperInvariant())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var canView = actionSet.Contains("VIEW");
        var canCreate = actionSet.Contains("CREATE");
        var canUpdate = actionSet.Contains("UPDATE");
        var canDelete = actionSet.Contains("DELETE");
        var canExportExcel = actionSet.Contains("EXPORT_EXCEL") || actionSet.Contains("EXPORT");
        var canExportPdf = actionSet.Contains("EXPORT_PDF") || actionSet.Contains("EXPORT");

        var isRemovingCoreAdminActions = !canView || !canCreate || !canUpdate || !canDelete;

        if (hasSystemAdminRole && isRemovingCoreAdminActions)
        {
            var errorKey = actorUserId == appUserId
                ? "security.accounts.messages.cannotRemoveSelfAdminActions"
                : "security.accounts.messages.cannotRemoveAdminActions";
            return new AuthorizeUserResult(false, errorKey);
        }

        var securityModule = await dbContext.Functions
            .AsNoTracking()
            .FirstOrDefaultAsync(f => f.FunctionCode == "SECURITY" && f.IsActive, cancellationToken);

        if (securityModule is not null && hasSystemAdminRole)
        {
            var securityFunctionIds = await dbContext.Functions
                .AsNoTracking()
                .Where(f => f.IsActive && (f.FunctionId == securityModule.FunctionId || f.ParentFunctionId == securityModule.FunctionId))
                .Select(f => f.FunctionId)
                .ToListAsync(cancellationToken);

            var isRemovingSecurity = securityFunctionIds.Any(sfId => !validFunctions.Contains(sfId));
            if (isRemovingSecurity)
            {
                var errorKey = actorUserId == appUserId
                    ? "security.accounts.messages.cannotDeauthorizeSelfSecurity"
                    : "security.accounts.messages.cannotDeauthorizeAdminSecurity";
                return new AuthorizeUserResult(false, errorKey);
            }
        }

        var toRemove = account.UserFunctionPermissions
            .Where(p => !validFunctions.Contains(p.FunctionId))
            .ToList();

        foreach (var p in toRemove)
        {
            account.UserFunctionPermissions.Remove(p);
            dbContext.UserFunctionPermissions.Remove(p);
        }

        var now = DateTime.UtcNow;

        foreach (var p in account.UserFunctionPermissions.Where(p => validFunctions.Contains(p.FunctionId)))
        {
            p.CanView = canView;
            p.CanCreate = canCreate;
            p.CanUpdate = canUpdate;
            p.CanDelete = canDelete;
            p.CanExport = canExportExcel;
            p.CanExportPdf = canExportPdf;
            p.AssignedAt = now;
            p.AssignedByUserId = actorUserId;
        }

        var existingFunctionIds = account.UserFunctionPermissions
            .Select(p => p.FunctionId)
            .ToHashSet();

        foreach (var fid in validFunctions)
        {
            if (!existingFunctionIds.Contains(fid))
            {
                account.UserFunctionPermissions.Add(new UserFunctionPermission
                {
                    AppUserId = appUserId,
                    FunctionId = fid,
                    CanView = canView,
                    CanCreate = canCreate,
                    CanUpdate = canUpdate,
                    CanDelete = canDelete,
                    CanExport = canExportExcel,
                    CanExportPdf = canExportPdf,
                    AssignedAt = now,
                    AssignedByUserId = actorUserId
                });
            }
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        securityCache.InvalidateUser(appUserId);
        return new AuthorizeUserResult(true);
    }

    private static readonly string[] AllActionCodes =
    [
        "VIEW",
        "CREATE",
        "UPDATE",
        "DELETE",
        "EXPORT_EXCEL",
        "EXPORT_PDF"
    ];

    public Task<UserEffectivePermissionsDto> GetUserEffectivePermissionsAsync(
        long appUserId,
        CancellationToken cancellationToken) =>
        securityCache.GetOrCreateEffectivePermissionsAsync(
            appUserId,
            () => LoadUserEffectivePermissionsFromDbAsync(appUserId, cancellationToken));

    private async Task<UserEffectivePermissionsDto> LoadUserEffectivePermissionsFromDbAsync(
        long appUserId,
        CancellationToken cancellationToken)
    {
        var account = await dbContext.AppUsers
            .AsNoTracking()
            .Include(u => u.UserRoleAppUsers)
                .ThenInclude(ur => ur.Role)
            .Include(u => u.UserFunctionPermissions)
                .ThenInclude(p => p.Function)
            .FirstOrDefaultAsync(u => u.AppUserId == appUserId, cancellationToken);

        if (account is null || !account.IsActive)
        {
            return new UserEffectivePermissionsDto(
                appUserId,
                false,
                Array.Empty<string>(),
                new Dictionary<string, ActionPermissionFlagsDto>());
        }

        var isUserAdmin = account.UserRoleAppUsers.Any(ur =>
            ur.Role != null && ur.Role.IsActive && ur.Role.RoleCode == "SYSTEM_ADMIN");

        var allFunctions = await dbContext.Functions
            .AsNoTracking()
            .Where(f => f.IsActive)
            .ToListAsync(cancellationToken);

        var resultDict = new Dictionary<string, ActionPermissionFlagsDto>(StringComparer.OrdinalIgnoreCase);

        var hasExplicitPermissions = account.UserFunctionPermissions.Count > 0;

        if (isUserAdmin && !hasExplicitPermissions)
        {
            foreach (var fn in allFunctions)
            {
                resultDict[fn.FunctionCode] = new ActionPermissionFlagsDto(true, true, true, true, true, true);
            }

            return new UserEffectivePermissionsDto(appUserId, true, AllActionCodes, resultDict);
        }

        var userPermMap = account.UserFunctionPermissions
            .Where(p => p.Function != null && p.Function.IsActive)
            .ToDictionary(p => p.Function.FunctionCode, StringComparer.OrdinalIgnoreCase);

        var securityModule = allFunctions.FirstOrDefault(f => f.FunctionCode == "SECURITY" && f.ParentFunctionId == null);
        var securityModuleId = securityModule?.FunctionId ?? -1;

        foreach (var fn in allFunctions)
        {
            if (userPermMap.TryGetValue(fn.FunctionCode, out var perm))
            {
                resultDict[fn.FunctionCode] = new ActionPermissionFlagsDto(
                    perm.CanView,
                    perm.CanCreate,
                    perm.CanUpdate,
                    perm.CanDelete,
                    perm.CanExport,
                    perm.CanExportPdf);
            }
            else if (!hasExplicitPermissions)
            {
                var isSecurity = fn.FunctionId == securityModuleId || fn.ParentFunctionId == securityModuleId;
                var defaultGranted = !isSecurity;
                resultDict[fn.FunctionCode] = new ActionPermissionFlagsDto(
                    defaultGranted,
                    defaultGranted,
                    defaultGranted,
                    defaultGranted,
                    defaultGranted,
                    defaultGranted);
            }
            else
            {
                resultDict[fn.FunctionCode] = new ActionPermissionFlagsDto(false, false, false, false, false, false);
            }
        }

        var effectiveActions = hasExplicitPermissions
            ? ExtractActionsFromPermissions(account.UserFunctionPermissions)
            : (isUserAdmin ? AllActionCodes : ExtractActionsFromPermissions(account.UserFunctionPermissions));

        return new UserEffectivePermissionsDto(appUserId, isUserAdmin, effectiveActions, resultDict);
    }

    private static IReadOnlyList<string> ExtractActionsFromPermissions(
        IEnumerable<UserFunctionPermission> permissions)
    {
        var actions = new List<string>();

        if (permissions.Any(p => p.CanView))
        {
            actions.Add("VIEW");
        }
        if (permissions.Any(p => p.CanCreate))
        {
            actions.Add("CREATE");
        }
        if (permissions.Any(p => p.CanUpdate))
        {
            actions.Add("UPDATE");
        }
        if (permissions.Any(p => p.CanDelete))
        {
            actions.Add("DELETE");
        }
        if (permissions.Any(p => p.CanExport))
        {
            actions.Add("EXPORT_EXCEL");
        }
        if (permissions.Any(p => p.CanExportPdf))
        {
            actions.Add("EXPORT_PDF");
        }

        return actions;
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: 2601 or 2627 };
}
