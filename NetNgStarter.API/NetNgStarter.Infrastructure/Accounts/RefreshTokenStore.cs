using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NetNgStarter.Application.Accounts.DTOs;
using NetNgStarter.Application.Accounts.Services;
using NetNgStarter.Domain.Accounts;
using NetNgStarter.Infrastructure.Data;

namespace NetNgStarter.Infrastructure.Accounts;

public sealed class RefreshTokenStore(
    NetNgStarterDbContext dbContext,
    ILogger<RefreshTokenStore> logger)
    : IRefreshTokenStore
{
    public async Task StoreAsync(
        long appUserId,
        string tokenHash,
        Guid familyId,
        DateTime expiresAtUtc,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        dbContext.RefreshTokens.Add(new RefreshToken
        {
            AppUserId = appUserId,
            TokenHash = tokenHash,
            FamilyId = familyId,
            ExpiresAtUtc = expiresAtUtc,
            CreatedAtUtc = now,
            CreatedByIp = Truncate(ipAddress, 64),
            UserAgent = Truncate(userAgent, 256)
        });

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task<RefreshTokenRotationResult> RotateAsync(
        string currentTokenHash,
        string newTokenHash,
        DateTime newExpiresAtUtc,
        string? ipAddress,
        string? userAgent,
        CancellationToken cancellationToken)
    {
        var strategy = dbContext.Database.CreateExecutionStrategy();

        return strategy.ExecuteAsync(async () =>
        {
            dbContext.ChangeTracker.Clear();

            await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

            var existing = await dbContext.RefreshTokens
                .Include(rt => rt.AppUser)
                .SingleOrDefaultAsync(rt => rt.TokenHash == currentTokenHash, cancellationToken);

            if (existing is null)
            {
                await transaction.CommitAsync(cancellationToken);
                return new RefreshTokenRotationResult(RefreshTokenRotationStatus.Invalid);
            }

            var now = DateTime.UtcNow;

            if (existing.RevokedAtUtc is not null)
            {
                // Replay / token reuse detected: revoke the entire token family immediately.
                await dbContext.RefreshTokens
                    .Where(rt => rt.FamilyId == existing.FamilyId && rt.RevokedAtUtc == null)
                    .ExecuteUpdateAsync(
                        setters => setters
                            .SetProperty(rt => rt.RevokedAtUtc, now)
                            .SetProperty(rt => rt.RevokedReason, "TokenReuseDetected"),
                        cancellationToken);

                await transaction.CommitAsync(cancellationToken);

                logger.LogWarning(
                    "Refresh token reuse detected for AppUserId {AppUserId} (FamilyId {FamilyId}). Entire session family revoked.",
                    existing.AppUserId,
                    existing.FamilyId);

                return new RefreshTokenRotationResult(RefreshTokenRotationStatus.ReuseDetected);
            }

            if (existing.ExpiresAtUtc <= now)
            {
                await transaction.CommitAsync(cancellationToken);
                return new RefreshTokenRotationResult(RefreshTokenRotationStatus.Expired);
            }

            if (existing.AppUser is null || !existing.AppUser.IsActive)
            {
                existing.RevokedAtUtc = now;
                existing.RevokedReason = "AccountInactive";
                await dbContext.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                return new RefreshTokenRotationResult(RefreshTokenRotationStatus.AccountInactive);
            }

            existing.RevokedAtUtc = now;
            existing.RevokedReason = "Rotated";
            existing.ReplacedByTokenHash = newTokenHash;

            dbContext.RefreshTokens.Add(new RefreshToken
            {
                AppUserId = existing.AppUserId,
                TokenHash = newTokenHash,
                FamilyId = existing.FamilyId,
                ExpiresAtUtc = newExpiresAtUtc,
                CreatedAtUtc = now,
                CreatedByIp = Truncate(ipAddress, 64),
                UserAgent = Truncate(userAgent, 256)
            });

            await dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return new RefreshTokenRotationResult(
                RefreshTokenRotationStatus.Success,
                existing.AppUser.AppUserId,
                existing.AppUser.Username,
                existing.AppUser.DisplayName);
        });
    }

    public async Task RevokeByTokenHashAsync(
        string tokenHash,
        string reason,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        await dbContext.RefreshTokens
            .Where(rt => rt.TokenHash == tokenHash && rt.RevokedAtUtc == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(rt => rt.RevokedAtUtc, now)
                    .SetProperty(rt => rt.RevokedReason, Truncate(reason, 100)),
                cancellationToken);
    }

    public async Task RevokeAllForUserAsync(
        long appUserId,
        string reason,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        await dbContext.RefreshTokens
            .Where(rt => rt.AppUserId == appUserId && rt.RevokedAtUtc == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(rt => rt.RevokedAtUtc, now)
                    .SetProperty(rt => rt.RevokedReason, Truncate(reason, 100)),
                cancellationToken);
    }

    private static string? Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }
}
