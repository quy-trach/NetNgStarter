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
