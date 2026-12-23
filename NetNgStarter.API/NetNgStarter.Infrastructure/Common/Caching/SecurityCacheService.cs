using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Primitives;
using NetNgStarter.Application.Security.Accounts.DTOs;

namespace NetNgStarter.Infrastructure.Common.Caching;

/// <summary>
/// Centralizes short-lived in-memory caching for hot security lookups
/// (IsActiveUser, IsSystemAdministrator, UserEffectivePermissions) with instant
/// invalidation when accounts, roles, permissions, or functions change.
/// </summary>
public sealed class SecurityCacheService(IMemoryCache memoryCache)
{
    private static readonly TimeSpan ActiveUserTtl = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan PermissionsTtl = TimeSpan.FromMinutes(3);

    private readonly object _tokenLock = new();
    private CancellationTokenSource _globalPermissionsResetCts = new();

    private static string ActiveKey(long appUserId) => $"sec:active:{appUserId}";
    private static string AdminKey(long appUserId) => $"sec:admin:{appUserId}";
    private static string PermsKey(long appUserId) => $"sec:perms:{appUserId}";

    public Task<bool> GetOrCreateIsActiveAsync(
        long appUserId,
        Func<Task<bool>> factory) =>
        memoryCache.GetOrCreateAsync(ActiveKey(appUserId), entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = ActiveUserTtl;
            return factory();
        });

    public Task<bool> GetOrCreateIsSystemAdminAsync(
        long appUserId,
        Func<Task<bool>> factory) =>
        memoryCache.GetOrCreateAsync(AdminKey(appUserId), entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = PermissionsTtl;
            entry.AddExpirationToken(GetGlobalPermissionsChangeToken());
            return factory();
        });

    public async Task<UserEffectivePermissionsDto> GetOrCreateEffectivePermissionsAsync(
        long appUserId,
        Func<Task<UserEffectivePermissionsDto>> factory)
    {
        var result = await memoryCache.GetOrCreateAsync(PermsKey(appUserId), entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = PermissionsTtl;
            entry.AddExpirationToken(GetGlobalPermissionsChangeToken());
            return factory();
        });

        return result!;
    }

    public void InvalidateUser(long appUserId)
    {
        memoryCache.Remove(ActiveKey(appUserId));
        memoryCache.Remove(AdminKey(appUserId));
        memoryCache.Remove(PermsKey(appUserId));
    }

    public void InvalidateAllPermissions()
    {
        CancellationTokenSource oldCts;
        lock (_tokenLock)
        {
            oldCts = _globalPermissionsResetCts;
            _globalPermissionsResetCts = new CancellationTokenSource();
        }

        try
        {
            oldCts.Cancel();
        }
        finally
        {
            oldCts.Dispose();
        }
    }

    private IChangeToken GetGlobalPermissionsChangeToken()
    {
        lock (_tokenLock)
        {
            return new CancellationChangeToken(_globalPermissionsResetCts.Token);
        }
    }
}
