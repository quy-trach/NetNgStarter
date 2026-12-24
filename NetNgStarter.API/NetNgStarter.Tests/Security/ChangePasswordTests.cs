using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using NetNgStarter.Application.Accounts.Commands;
using NetNgStarter.Application.Accounts.Services;
using NetNgStarter.Domain.Accounts;
using NetNgStarter.Infrastructure.Accounts;
using NetNgStarter.Infrastructure.Common.Caching;
using NetNgStarter.Tests.TestInfrastructure;
using Xunit;

namespace NetNgStarter.Tests.Security;

public sealed class ChangePasswordTests
{
    private const string InitialPassword = "InitialPassword@123";
    private const string UpdatedPassword = "UpdatedPassword@456";

    [Fact]
    public async Task Handle_WrongCurrentPassword_ReturnsInvalidCurrentPasswordError()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        var (handler, user, _) = await BuildHarnessAsync(db);

        var result = await handler.Handle(
            new ChangePasswordCommand(user.AppUserId, "WrongPassword@999", UpdatedPassword),
            CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal("auth.changePassword.messages.invalidCurrentPassword", result.Error);
        Assert.Null(result.Session);
    }

    [Fact]
    public async Task Handle_SameAsCurrentPassword_ReturnsSamePasswordError()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        var (handler, user, _) = await BuildHarnessAsync(db);

        var result = await handler.Handle(
            new ChangePasswordCommand(user.AppUserId, InitialPassword, InitialPassword),
            CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Equal("auth.changePassword.messages.samePassword", result.Error);
        Assert.Null(result.Session);
    }

    [Fact]
    public async Task Handle_ValidPasswordChange_UpdatesHashRevokesOldSessionsAndIssuesNewSession()
    {
        await using var db = await SqliteTestDatabase.CreateAsync();
        var (handler, user, passwordHasher) = await BuildHarnessAsync(db);

        // Seed an existing active session from another device
        db.DbContext.RefreshTokens.Add(new RefreshToken
        {
            AppUserId = user.AppUserId,
            TokenHash = "OLD_DEVICE_TOKEN_HASH",
            FamilyId = Guid.NewGuid(),
            ExpiresAtUtc = DateTime.UtcNow.AddDays(5),
            CreatedAtUtc = DateTime.UtcNow
        });
        await db.DbContext.SaveChangesAsync();

        var result = await handler.Handle(
            new ChangePasswordCommand(user.AppUserId, InitialPassword, UpdatedPassword, "127.0.0.1", "xUnit"),
            CancellationToken.None);

        Assert.True(result.Succeeded);
        Assert.NotNull(result.Session);
        Assert.Equal("fake-jwt-token", result.Session!.AccessToken);
        Assert.False(string.IsNullOrWhiteSpace(result.Session.RefreshToken));

        // Verify password hash was updated
        var persistedUser = await db.DbContext.AppUsers
            .AsNoTracking()
            .SingleAsync(u => u.AppUserId == user.AppUserId);

        Assert.False(passwordHasher.Verify(persistedUser.PasswordHash, InitialPassword));
        Assert.True(passwordHasher.Verify(persistedUser.PasswordHash, UpdatedPassword));

        // Verify old session revoked with PasswordChanged and exactly 1 fresh active session exists
        var tokens = await db.DbContext.RefreshTokens
            .AsNoTracking()
            .OrderBy(t => t.RefreshTokenId)
            .ToListAsync();

        Assert.Equal(2, tokens.Count);
        Assert.Equal("OLD_DEVICE_TOKEN_HASH", tokens[0].TokenHash);
        Assert.NotNull(tokens[0].RevokedAtUtc);
        Assert.Equal("PasswordChanged", tokens[0].RevokedReason);

        Assert.Null(tokens[1].RevokedAtUtc);
    }

    private static async Task<(ChangePasswordHandler Handler, AppUser User, PasswordHashService Hasher)> BuildHarnessAsync(
        SqliteTestDatabase db)
    {
        var passwordHasher = new PasswordHashService();
        var user = new AppUser
        {
            Username = "admin",
            DisplayName = "Administrator",
            PasswordHash = passwordHasher.Hash(InitialPassword),
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            RowVersion = [1]
        };

        db.DbContext.AppUsers.Add(user);
        await db.DbContext.SaveChangesAsync();

        var memoryCache = new MemoryCache(new MemoryCacheOptions());
        var securityCache = new SecurityCacheService(memoryCache);
        var accountStore = new AccountAuthenticationStore(db.DbContext, securityCache);
        var refreshTokenStore = new RefreshTokenStore(db.DbContext, NullLogger<RefreshTokenStore>.Instance);
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Authentication:RefreshTokenLifetimeDays"] = "7"
            })
            .Build();
        var refreshTokenService = new RefreshTokenService(configuration);

        var handler = new ChangePasswordHandler(
            accountStore,
            passwordHasher,
            new StubAccessTokenService(),
            refreshTokenService,
            refreshTokenStore);

        return (handler, user, passwordHasher);
    }

    private sealed class StubAccessTokenService : IAccessTokenService
    {
        public (string AccessToken, DateTime ExpiresAtUtc) Create(
            long appUserId,
            string username,
            string displayName) =>
            ("fake-jwt-token", DateTime.UtcNow.AddMinutes(30));
    }
}
