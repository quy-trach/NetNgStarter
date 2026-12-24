using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NetNgStarter.Application.Accounts.DTOs;
using NetNgStarter.Domain.Accounts;
using NetNgStarter.Infrastructure.Accounts;
using NetNgStarter.Tests.TestInfrastructure;
using Xunit;

namespace NetNgStarter.Tests.Security;

public sealed class RefreshTokenRotationTests
{
    [Fact]
    public async Task RotateAsync_ValidToken_RotatesAndRevokesPreviousToken()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        var user = await SeedUserAsync(db.DbContext, isActive: true);
        var store = new RefreshTokenStore(db.DbContext, NullLogger<RefreshTokenStore>.Instance);

        var familyId = Guid.NewGuid();
        var originalHash = "HASH_ORIGINAL_1";
        var replacementHash = "HASH_REPLACEMENT_2";

        await store.StoreAsync(
            user.AppUserId,
            originalHash,
            familyId,
            DateTime.UtcNow.AddDays(7),
            "127.0.0.1",
            "xUnit",
            CancellationToken.None);

        var result = await store.RotateAsync(
            originalHash,
            replacementHash,
            DateTime.UtcNow.AddDays(7),
            "127.0.0.1",
            "xUnit",
            CancellationToken.None);

        Assert.Equal(RefreshTokenRotationStatus.Success, result.Status);
        Assert.Equal(user.AppUserId, result.AppUserId);
        Assert.Equal(user.Username, result.Username);

        var tokens = await db.DbContext.RefreshTokens
            .AsNoTracking()
            .OrderBy(t => t.RefreshTokenId)
            .ToListAsync();

        Assert.Equal(2, tokens.Count);
        Assert.Equal("Rotated", tokens[0].RevokedReason);
        Assert.Equal(replacementHash, tokens[0].ReplacedByTokenHash);
        Assert.NotNull(tokens[0].RevokedAtUtc);

        Assert.Equal(familyId, tokens[1].FamilyId);
        Assert.Equal(replacementHash, tokens[1].TokenHash);
        Assert.Null(tokens[1].RevokedAtUtc);
    }

    [Fact]
    public async Task RotateAsync_ReusedRevokedToken_RevokesEntireSessionFamily()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        var user = await SeedUserAsync(db.DbContext, isActive: true);
        var store = new RefreshTokenStore(db.DbContext, NullLogger<RefreshTokenStore>.Instance);

        var familyId = Guid.NewGuid();
        await store.StoreAsync(
            user.AppUserId,
            "TOKEN_V1",
            familyId,
            DateTime.UtcNow.AddDays(7),
            "10.0.0.1",
            "xUnit",
            CancellationToken.None);

        // Legitimate rotation: V1 -> V2
        var firstRotation = await store.RotateAsync(
            "TOKEN_V1",
            "TOKEN_V2",
            DateTime.UtcNow.AddDays(7),
            "10.0.0.1",
            "xUnit",
            CancellationToken.None);
        Assert.Equal(RefreshTokenRotationStatus.Success, firstRotation.Status);

        // Replay attack: attacker submits already-rotated V1
        var replayResult = await store.RotateAsync(
            "TOKEN_V1",
            "TOKEN_ATTACKER",
            DateTime.UtcNow.AddDays(7),
            "203.0.113.5",
            "Attacker",
            CancellationToken.None);

        Assert.Equal(RefreshTokenRotationStatus.ReuseDetected, replayResult.Status);

        // Active child token V2 in the same family must be revoked immediately
        var activeToken = await db.DbContext.RefreshTokens
            .AsNoTracking()
            .SingleAsync(t => t.TokenHash == "TOKEN_V2");

        Assert.NotNull(activeToken.RevokedAtUtc);
        Assert.Equal("TokenReuseDetected", activeToken.RevokedReason);
        Assert.False(await db.DbContext.RefreshTokens.AnyAsync(t => t.TokenHash == "TOKEN_ATTACKER"));
    }

    [Fact]
    public async Task RotateAsync_ExpiredToken_ReturnsExpiredWithoutIssuingNewToken()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        var user = await SeedUserAsync(db.DbContext, isActive: true);
        var store = new RefreshTokenStore(db.DbContext, NullLogger<RefreshTokenStore>.Instance);

        await store.StoreAsync(
            user.AppUserId,
            "TOKEN_EXPIRED",
            Guid.NewGuid(),
            DateTime.UtcNow.AddMinutes(-5),
            "127.0.0.1",
            "xUnit",
            CancellationToken.None);

        var result = await store.RotateAsync(
            "TOKEN_EXPIRED",
            "TOKEN_NEW",
            DateTime.UtcNow.AddDays(7),
            "127.0.0.1",
            "xUnit",
            CancellationToken.None);

        Assert.Equal(RefreshTokenRotationStatus.Expired, result.Status);
        Assert.Equal(1, await db.DbContext.RefreshTokens.CountAsync());
    }

    [Fact]
    public async Task RotateAsync_InactiveUser_ReturnsAccountInactiveAndRevokesToken()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        var user = await SeedUserAsync(db.DbContext, isActive: false);
        var store = new RefreshTokenStore(db.DbContext, NullLogger<RefreshTokenStore>.Instance);

        await store.StoreAsync(
            user.AppUserId,
            "TOKEN_INACTIVE_USER",
            Guid.NewGuid(),
            DateTime.UtcNow.AddDays(7),
            "127.0.0.1",
            "xUnit",
            CancellationToken.None);

        var result = await store.RotateAsync(
            "TOKEN_INACTIVE_USER",
            "TOKEN_NEW",
            DateTime.UtcNow.AddDays(7),
            "127.0.0.1",
            "xUnit",
            CancellationToken.None);

        Assert.Equal(RefreshTokenRotationStatus.AccountInactive, result.Status);

        var token = await db.DbContext.RefreshTokens
            .AsNoTracking()
            .SingleAsync(t => t.TokenHash == "TOKEN_INACTIVE_USER");

        Assert.NotNull(token.RevokedAtUtc);
        Assert.Equal("AccountInactive", token.RevokedReason);
    }

    private static async Task<AppUser> SeedUserAsync(
        Infrastructure.Data.NetNgStarterDbContext dbContext,
        bool isActive)
    {
        var user = new AppUser
        {
            Username = "tester",
            DisplayName = "Test User",
            PasswordHash = "v1$310000$placeholder$placeholder",
            IsActive = isActive,
            CreatedAt = DateTime.UtcNow,
            RowVersion = [1]
        };

        dbContext.AppUsers.Add(user);
        await dbContext.SaveChangesAsync();
        return user;
    }
}
