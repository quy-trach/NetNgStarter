using System.Net;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using NetNgStarter.Domain.Accounts;
using NetNgStarter.Infrastructure.Common.Interceptors;
using NetNgStarter.Tests.TestInfrastructure;
using Xunit;

namespace NetNgStarter.Tests.Security;

public sealed class AuditLogInterceptorTests
{
    [Fact]
    public async Task SaveChangesAsync_CreatingAndUpdatingUser_RedactsSensitiveFieldsAndRecordsDiff()
    {
        var httpContext = new DefaultHttpContext
        {
            TraceIdentifier = "trace-audit-001",
            User = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim("account_id", "42"),
                new Claim(ClaimTypes.Name, "auditor")
            ], "TestAuth"))
        };
        httpContext.Connection.RemoteIpAddress = IPAddress.Parse("192.168.10.25");

        var interceptor = new AuditSaveChangesInterceptor(new HttpContextAccessor { HttpContext = httpContext });
        await using var db = await SqliteTestDatabase.CreateAsync(interceptor);

        // 1. CREATE user with sensitive PasswordHash
        var user = new AppUser
        {
            Username = "jdoe",
            DisplayName = "Jane Doe",
            PasswordHash = "SUPER_SECRET_HASH_VALUE_1",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            RowVersion = [1]
        };

        db.DbContext.AppUsers.Add(user);
        await db.DbContext.SaveChangesAsync();

        // 2. UPDATE DisplayName and PasswordHash
        user.DisplayName = "Jane Updated";
        user.PasswordHash = "SUPER_SECRET_HASH_VALUE_2";
        await db.DbContext.SaveChangesAsync();

        var logs = await db.DbContext.AuditLogs
            .AsNoTracking()
            .OrderBy(a => a.AuditLogId)
            .ToListAsync();

        Assert.Equal(2, logs.Count);

        // CREATE audit verification
        var createLog = logs[0];
        Assert.Equal("CREATE", createLog.Action);
        Assert.Equal("AppUser", createLog.EntityName);
        Assert.Equal(user.AppUserId.ToString(), createLog.EntityId);
        Assert.Equal(42, createLog.ActorUserId);
        Assert.Equal("auditor", createLog.ActorUsername);
        Assert.Equal("192.168.10.25", createLog.IpAddress);
        Assert.NotNull(createLog.NewValues);
        Assert.DoesNotContain("SUPER_SECRET_HASH_VALUE_1", createLog.NewValues!);
        Assert.Contains("[REDACTED]", createLog.NewValues!);

        // UPDATE audit verification
        var updateLog = logs[1];
        Assert.Equal("UPDATE", updateLog.Action);
        Assert.NotNull(updateLog.OldValues);
        Assert.NotNull(updateLog.NewValues);
        Assert.NotNull(updateLog.ChangedColumns);

        Assert.DoesNotContain("SUPER_SECRET_HASH_VALUE_1", updateLog.OldValues!);
        Assert.DoesNotContain("SUPER_SECRET_HASH_VALUE_2", updateLog.NewValues!);
        Assert.Contains("[REDACTED]", updateLog.OldValues!);
        Assert.Contains("[REDACTED]", updateLog.NewValues!);

        var changedColumns = JsonSerializer.Deserialize<string[]>(updateLog.ChangedColumns!);
        Assert.NotNull(changedColumns);
        Assert.Contains("DisplayName", changedColumns!);
        Assert.Contains("PasswordHash", changedColumns!);
        Assert.DoesNotContain("RowVersion", changedColumns!);
    }

    [Fact]
    public async Task SaveChangesAsync_AddingRefreshToken_DoesNotCreateAuditLog()
    {
        var interceptor = new AuditSaveChangesInterceptor(new HttpContextAccessor());
        await using var db = await SqliteTestDatabase.CreateAsync(interceptor);

        var user = new AppUser
        {
            Username = "tokenuser",
            DisplayName = "Token User",
            PasswordHash = "SECRET_HASH",
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            RowVersion = [1]
        };

        db.DbContext.AppUsers.Add(user);
        await db.DbContext.SaveChangesAsync();

        // Clear the user creation audit log to isolate RefreshToken persistence
        db.DbContext.AuditLogs.RemoveRange(db.DbContext.AuditLogs);
        await db.DbContext.SaveChangesAsync();

        db.DbContext.RefreshTokens.Add(new RefreshToken
        {
            AppUserId = user.AppUserId,
            TokenHash = "SENSITIVE_TOKEN_HASH_MUST_NOT_BE_AUDITED",
            FamilyId = Guid.NewGuid(),
            ExpiresAtUtc = DateTime.UtcNow.AddDays(7),
            CreatedAtUtc = DateTime.UtcNow
        });
        await db.DbContext.SaveChangesAsync();

        Assert.Empty(await db.DbContext.AuditLogs.AsNoTracking().ToListAsync());
    }
}
