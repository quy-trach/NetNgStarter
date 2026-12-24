using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using NetNgStarter.Application.Security.Accounts.DTOs;
using NetNgStarter.Domain.Accounts;
using NetNgStarter.Infrastructure.Common.Caching;
using NetNgStarter.Infrastructure.Security.Accounts;
using NetNgStarter.Tests.TestInfrastructure;
using Xunit;

namespace NetNgStarter.Tests.Security;

public sealed class AdminSelfLockoutTests
{
    [Fact]
    public async Task UpdateAccountAsync_AdminDeactivatingSelf_IsRejected()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        var (store, admin, adminRole, _) = await SeedAdminScenarioAsync(db);

        var result = await store.UpdateAccountAsync(
            admin.AppUserId,
            new UpdateAccountDto("Admin", IsActive: false, RoleIds: [adminRole.RoleId]),
            passwordHash: null,
            actorUserId: admin.AppUserId,
            CancellationToken.None);

        Assert.Equal(AccountMutationStatus.Invalid, result.Status);
        Assert.Equal("security.accounts.messages.cannotDeactivateSelf", result.Error);
    }

    [Fact]
    public async Task UpdateAccountAsync_AdminChangingOwnRoles_IsRejected()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        var (store, admin, _, staffRole) = await SeedAdminScenarioAsync(db);

        var result = await store.UpdateAccountAsync(
            admin.AppUserId,
            new UpdateAccountDto("Admin", IsActive: true, RoleIds: [staffRole.RoleId]),
            passwordHash: null,
            actorUserId: admin.AppUserId,
            CancellationToken.None);

        Assert.Equal(AccountMutationStatus.InvalidRoles, result.Status);
        Assert.Equal("security.accounts.messages.cannotChangeRolesSelf", result.Error);
    }

    [Fact]
    public async Task UpdateAccountAsync_RemovingLastSystemAdmin_IsRejected()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        var (store, admin, _, staffRole) = await SeedAdminScenarioAsync(db);

        // Simulate a different actor trying to demote the sole active SYSTEM_ADMIN
        var otherActorId = admin.AppUserId + 999;

        var result = await store.UpdateAccountAsync(
            admin.AppUserId,
            new UpdateAccountDto("Admin", IsActive: true, RoleIds: [staffRole.RoleId]),
            passwordHash: null,
            actorUserId: otherActorId,
            CancellationToken.None);

        Assert.Equal(AccountMutationStatus.Invalid, result.Status);
        Assert.Equal("security.accounts.messages.cannotRemoveLastAdmin", result.Error);
    }

    [Fact]
    public async Task AuthorizeUserAsync_AdminRemovingOwnCoreActions_IsRejected()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        var (store, admin, _, _) = await SeedAdminScenarioAsync(db);
        var functionIds = await SeedSecurityFunctionsAsync(db);

        var result = await store.AuthorizeUserAsync(
            admin.AppUserId,
            functionIds,
            actions: ["VIEW"], // Missing CREATE, UPDATE, DELETE
            actorUserId: admin.AppUserId,
            CancellationToken.None);

        Assert.False(result.Success);
        Assert.Equal("security.accounts.messages.cannotRemoveSelfAdminActions", result.Error);
    }

    [Fact]
    public async Task AuthorizeUserAsync_RemovingAnotherAdminCoreActions_IsRejected()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        var (store, admin, _, _) = await SeedAdminScenarioAsync(db);
        var functionIds = await SeedSecurityFunctionsAsync(db);

        var otherActorId = admin.AppUserId + 999;

        var result = await store.AuthorizeUserAsync(
            admin.AppUserId,
            functionIds,
            actions: [], // Stripping core actions from any SYSTEM_ADMIN is rejected
            actorUserId: otherActorId,
            CancellationToken.None);

        Assert.False(result.Success);
        Assert.Equal("security.accounts.messages.cannotRemoveAdminActions", result.Error);
    }

    [Fact]
    public async Task AuthorizeUserAsync_RemovingAnotherAdminSecurityModule_IsRejected()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        var (store, admin, _, _) = await SeedAdminScenarioAsync(db);
        _ = await SeedSecurityFunctionsAsync(db);

        var otherActorId = admin.AppUserId + 999;

        var result = await store.AuthorizeUserAsync(
            admin.AppUserId,
            functionIds: [], // Stripping SECURITY module from any SYSTEM_ADMIN is rejected
            actions: ["VIEW", "CREATE", "UPDATE", "DELETE"],
            actorUserId: otherActorId,
            CancellationToken.None);

        Assert.False(result.Success);
        Assert.Equal("security.accounts.messages.cannotDeauthorizeAdminSecurity", result.Error);
    }

    [Fact]
    public async Task UpdateAccountAsync_DemotingSecondAdmin_CleansUpStaleSecurityPermissions()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        var (store, admin1, adminRole, staffRole) = await SeedAdminScenarioAsync(db);
        var securityFunctionIds = await SeedSecurityFunctionsAsync(db);

        var homeFunction = new Function
        {
            FunctionCode = "HOME",
            NameVi = "1. Trang chủ",
            NameEn = "1. Home",
            FunctionType = "MODULE",
            Route = "/",
            IsActive = true,
            DisplayOrder = 1,
            CreatedAt = DateTime.UtcNow,
            RowVersion = [1]
        };
        db.DbContext.Functions.Add(homeFunction);

        var admin2 = new AppUser
        {
            Username = "admin2",
            DisplayName = "Second Admin",
            PasswordHash = "v1$310000$placeholder$placeholder",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            RowVersion = [1]
        };
        db.DbContext.AppUsers.Add(admin2);
        await db.DbContext.SaveChangesAsync();

        db.DbContext.UserRoles.Add(new UserRole
        {
            AppUserId = admin2.AppUserId,
            RoleId = adminRole.RoleId,
            AssignedAt = DateTime.UtcNow
        });

        foreach (var fid in securityFunctionIds.Append(homeFunction.FunctionId))
        {
            db.DbContext.UserFunctionPermissions.Add(new UserFunctionPermission
            {
                AppUserId = admin2.AppUserId,
                FunctionId = fid,
                CanView = true,
                CanCreate = true,
                CanUpdate = true,
                CanDelete = true,
                AssignedAt = DateTime.UtcNow
            });
        }
        await db.DbContext.SaveChangesAsync();

        // Admin 1 demotes Admin 2 from SYSTEM_ADMIN to STAFF
        var demoteResult = await store.UpdateAccountAsync(
            admin2.AppUserId,
            new UpdateAccountDto("Second Admin", IsActive: true, RoleIds: [staffRole.RoleId]),
            passwordHash: null,
            actorUserId: admin1.AppUserId,
            CancellationToken.None);

        Assert.Equal(AccountMutationStatus.Success, demoteResult.Status);

        var remainingFunctionIds = await db.DbContext.UserFunctionPermissions
            .AsNoTracking()
            .Where(p => p.AppUserId == admin2.AppUserId)
            .Select(p => p.FunctionId)
            .ToListAsync();

        // SECURITY & ADMIN_USERS removed; HOME preserved
        Assert.Single(remainingFunctionIds);
        Assert.Equal(homeFunction.FunctionId, remainingFunctionIds[0]);

        // GetUserAuthorizations reflects IsSystemAdmin = false after demotion
        var authAfter = await store.GetUserAuthorizationsAsync(admin2.AppUserId, CancellationToken.None);
        Assert.NotNull(authAfter);
        Assert.False(authAfter!.IsSystemAdmin);
    }

    [Fact]
    public async Task AuthorizeUserAsync_AdminRemovingOptionalExportActionsForSelf_IsAllowed()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        var (store, admin, _, _) = await SeedAdminScenarioAsync(db);
        var functionIds = await SeedSecurityFunctionsAsync(db);

        var result = await store.AuthorizeUserAsync(
            admin.AppUserId,
            functionIds,
            actions: ["VIEW", "CREATE", "UPDATE", "DELETE"], // Optional EXPORT_EXCEL / EXPORT_PDF removed
            actorUserId: admin.AppUserId,
            CancellationToken.None);

        Assert.True(result.Success);
    }

    private static async Task<IReadOnlyList<int>> SeedSecurityFunctionsAsync(SqliteTestDatabase db)
    {
        var securityModule = new Function
        {
            FunctionCode = "SECURITY",
            NameVi = "2. Bảo mật & Hệ thống",
            NameEn = "2. Security & System",
            FunctionType = "MODULE",
            IsActive = true,
            DisplayOrder = 2,
            CreatedAt = DateTime.UtcNow,
            RowVersion = [1]
        };

        db.DbContext.Functions.Add(securityModule);
        await db.DbContext.SaveChangesAsync();

        var accountsFeature = new Function
        {
            ParentFunctionId = securityModule.FunctionId,
            FunctionCode = "ADMIN_USERS",
            NameVi = "2.1. Quản lý tài khoản",
            NameEn = "2.1. Account Management",
            FunctionType = "FEATURE",
            Route = "/security/accounts",
            IsActive = true,
            DisplayOrder = 1,
            CreatedAt = DateTime.UtcNow,
            RowVersion = [1]
        };

        db.DbContext.Functions.Add(accountsFeature);
        await db.DbContext.SaveChangesAsync();

        return [securityModule.FunctionId, accountsFeature.FunctionId];
    }

    private static async Task<(AccountManagementStore Store, AppUser Admin, Role AdminRole, Role StaffRole)>
        SeedAdminScenarioAsync(SqliteTestDatabase db)
    {
        var adminRole = new Role
        {
            RoleCode = "SYSTEM_ADMIN",
            RoleName = "System Administrator",
            IsActive = true,
            DisplayOrder = 1,
            CreatedAt = DateTime.UtcNow,
            RowVersion = [1]
        };

        var staffRole = new Role
        {
            RoleCode = "STAFF",
            RoleName = "Staff",
            IsActive = true,
            DisplayOrder = 2,
            CreatedAt = DateTime.UtcNow,
            RowVersion = [1]
        };

        var admin = new AppUser
        {
            Username = "admin",
            DisplayName = "Administrator",
            PasswordHash = "v1$310000$placeholder$placeholder",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            RowVersion = [1]
        };

        db.DbContext.Roles.AddRange(adminRole, staffRole);
        db.DbContext.AppUsers.Add(admin);
        await db.DbContext.SaveChangesAsync();

        db.DbContext.UserRoles.Add(new UserRole
        {
            AppUserId = admin.AppUserId,
            RoleId = adminRole.RoleId,
            AssignedAt = DateTime.UtcNow
        });
        await db.DbContext.SaveChangesAsync();

        var cache = new SecurityCacheService(new MemoryCache(new MemoryCacheOptions()));
        var store = new AccountManagementStore(db.DbContext, cache);

        return (store, admin, adminRole, staffRole);
    }
}
