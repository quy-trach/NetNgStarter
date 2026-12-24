using NetNgStarter.Application.Accounts.DTOs;
using NetNgStarter.Application.Accounts.Services;
using NetNgStarter.Infrastructure.Common.Caching;
using NetNgStarter.Infrastructure.Data;

namespace NetNgStarter.Infrastructure.Accounts;

public sealed class AccountAuthenticationStore(
    NetNgStarterDbContext dbContext,
    SecurityCacheService securityCache)
    : IAccountAuthenticationStore
{
    public async Task<LoginUser?> FindLoginUserAsync(
        string username,
        CancellationToken cancellationToken)
    {
        var user = await dbContext.AppUsers
            .AsNoTracking()
            .SingleOrDefaultAsync(account => account.Username == username, cancellationToken);

        return user is null
            ? null
            : new LoginUser(
                user.AppUserId,
                user.Username,
                user.PasswordHash,
                user.DisplayName,
                user.IsActive);
    }

    public async Task<LoginUser?> FindLoginUserByIdAsync(
        long appUserId,
        CancellationToken cancellationToken)
    {
        var user = await dbContext.AppUsers
            .AsNoTracking()
            .SingleOrDefaultAsync(account => account.AppUserId == appUserId, cancellationToken);

        return user is null
            ? null
            : new LoginUser(
                user.AppUserId,
                user.Username,
                user.PasswordHash,
                user.DisplayName,
                user.IsActive);
    }

    public async Task<bool> UpdatePasswordHashAsync(
        long appUserId,
        string newPasswordHash,
        long actorUserId,
        CancellationToken cancellationToken)
    {
        var user = await dbContext.AppUsers
            .SingleOrDefaultAsync(account => account.AppUserId == appUserId && account.IsActive, cancellationToken);

        if (user is null)
        {
            return false;
        }

        user.PasswordHash = newPasswordHash;
        user.UpdatedAt = DateTime.UtcNow;
        user.UpdatedByUserId = actorUserId;

        await dbContext.SaveChangesAsync(cancellationToken);
        securityCache.InvalidateUser(appUserId);
        return true;
    }

    public Task<bool> IsActiveUserAsync(
        long appUserId,
        CancellationToken cancellationToken) =>
        securityCache.GetOrCreateIsActiveAsync(
            appUserId,
            () => dbContext.AppUsers
                .AsNoTracking()
                .AnyAsync(
                    account => account.AppUserId == appUserId && account.IsActive,
                    cancellationToken));
}
