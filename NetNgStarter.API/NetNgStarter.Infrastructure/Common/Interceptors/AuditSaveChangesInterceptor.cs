using System.Runtime.CompilerServices;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;
using NetNgStarter.Domain.Accounts;
using NetNgStarter.Domain.Security;

namespace NetNgStarter.Infrastructure.Common.Interceptors;

public sealed class AuditSaveChangesInterceptor(IHttpContextAccessor httpContextAccessor)
    : SaveChangesInterceptor
{
    private const string RedactedValue = "[REDACTED]";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private static readonly ConditionalWeakTable<DbContext, List<PendingAuditEntry>> PendingByContext = new();

    private static readonly HashSet<string> SensitivePropertyNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "PasswordHash",
        "Password",
        "TokenHash",
        "Secret",
        "SecurityStamp"
    };

    private static readonly HashSet<string> IgnoredPropertyNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "RowVersion"
    };

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        CaptureAuditEntries(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        CaptureAuditEntries(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override int SavedChanges(
        SaveChangesCompletedEventData eventData,
        int result)
    {
        PersistPendingAuditsSync(eventData.Context);
        return base.SavedChanges(eventData, result);
    }

    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData,
        int result,
        CancellationToken cancellationToken = default)
    {
        await PersistPendingAuditsAsync(eventData.Context, cancellationToken);
        return await base.SavedChangesAsync(eventData, result, cancellationToken);
    }

    public override void SaveChangesFailed(DbContextErrorEventData eventData)
    {
        ClearPendingAudits(eventData.Context);
        base.SaveChangesFailed(eventData);
    }

    public override Task SaveChangesFailedAsync(
        DbContextErrorEventData eventData,
        CancellationToken cancellationToken = default)
    {
        ClearPendingAudits(eventData.Context);
        return base.SaveChangesFailedAsync(eventData, cancellationToken);
    }

    private void CaptureAuditEntries(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        // Clear any leftover entries from a previously failed or retried execution
        PendingByContext.Remove(context);

        var (actorUserId, actorUsername, ipAddress, traceId) = ResolveActorContext();
        var pending = new List<PendingAuditEntry>();

        context.ChangeTracker.DetectChanges();

        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.Entity is AuditLog ||
                entry.Entity is RefreshToken ||
                entry.State is EntityState.Detached or EntityState.Unchanged)
            {
                continue;
            }

            var auditEntry = BuildPendingAuditEntry(
                entry,
                actorUserId,
                actorUsername,
                ipAddress,
                traceId);

            if (auditEntry is not null)
            {
                pending.Add(auditEntry);
            }
        }

        if (pending.Count > 0)
        {
            PendingByContext.AddOrUpdate(context, pending);
        }
    }

    private static PendingAuditEntry? BuildPendingAuditEntry(
        EntityEntry entry,
        long? actorUserId,
        string? actorUsername,
        string? ipAddress,
        string? traceId)
    {
        var action = entry.State switch
        {
            EntityState.Added => "CREATE",
            EntityState.Modified => "UPDATE",
            EntityState.Deleted => "DELETE",
            _ => string.Empty
        };

        if (string.IsNullOrEmpty(action))
        {
            return null;
        }

        var oldValues = new Dictionary<string, object?>(StringComparer.Ordinal);
        var newValues = new Dictionary<string, object?>(StringComparer.Ordinal);
        var changedColumns = new List<string>();
        var keyProperties = new List<PropertyEntry>();

        foreach (var prop in entry.Properties)
        {
            var propName = prop.Metadata.Name;

            if (prop.Metadata.IsPrimaryKey())
            {
                keyProperties.Add(prop);
            }

            if (IgnoredPropertyNames.Contains(propName))
            {
                continue;
            }

            var isSensitive = SensitivePropertyNames.Contains(propName);

            switch (entry.State)
            {
                case EntityState.Added:
                    newValues[propName] = isSensitive ? RedactedValue : prop.CurrentValue;
                    break;

                case EntityState.Deleted:
                    oldValues[propName] = isSensitive ? RedactedValue : prop.OriginalValue;
                    break;

                case EntityState.Modified:
                    if (!prop.IsModified || Equals(prop.OriginalValue, prop.CurrentValue))
                    {
                        continue;
                    }

                    changedColumns.Add(propName);
                    oldValues[propName] = isSensitive ? RedactedValue : prop.OriginalValue;
                    newValues[propName] = isSensitive ? RedactedValue : prop.CurrentValue;
                    break;
            }
        }

        if (entry.State == EntityState.Modified && changedColumns.Count == 0)
        {
            return null;
        }

        return new PendingAuditEntry
        {
            EntityName = entry.Metadata.ClrType.Name,
            Action = action,
            ActorUserId = actorUserId,
            ActorUsername = actorUsername,
            IpAddress = ipAddress,
            TraceId = traceId,
            KeyProperties = keyProperties,
            OldValues = oldValues,
            NewValues = newValues,
            ChangedColumns = changedColumns
        };
    }

    private static List<AuditLog>? FinalizePendingLogs(DbContext? context)
    {
        if (context is null || !PendingByContext.TryGetValue(context, out var pending))
        {
            return null;
        }

        PendingByContext.Remove(context);

        if (pending.Count == 0)
        {
            return null;
        }

        var now = DateTime.UtcNow;
        var logs = new List<AuditLog>(pending.Count);

        foreach (var item in pending)
        {
            var entityId = BuildEntityId(item.KeyProperties);

            // Ensure newly generated identity primary keys also appear in NewValues
            if (item.Action == "CREATE")
            {
                foreach (var keyProp in item.KeyProperties)
                {
                    item.NewValues[keyProp.Metadata.Name] = keyProp.CurrentValue;
                }
            }

            logs.Add(new AuditLog
            {
                ActorUserId = item.ActorUserId,
                ActorUsername = Truncate(item.ActorUsername, 100),
                Action = item.Action,
                EntityName = Truncate(item.EntityName, 100) ?? "Unknown",
                EntityId = Truncate(entityId, 128) ?? "-",
                OldValues = item.OldValues.Count > 0 ? JsonSerializer.Serialize(item.OldValues, JsonOptions) : null,
                NewValues = item.NewValues.Count > 0 ? JsonSerializer.Serialize(item.NewValues, JsonOptions) : null,
                ChangedColumns = item.ChangedColumns.Count > 0 ? JsonSerializer.Serialize(item.ChangedColumns, JsonOptions) : null,
                IpAddress = Truncate(item.IpAddress, 64),
                TraceId = Truncate(item.TraceId, 64),
                CreatedAtUtc = now
            });
        }

        return logs;
    }

    private static async Task PersistPendingAuditsAsync(
        DbContext? context,
        CancellationToken cancellationToken)
    {
        var logs = FinalizePendingLogs(context);
        if (context is null || logs is null || logs.Count == 0)
        {
            return;
        }

        context.Set<AuditLog>().AddRange(logs);
        await context.SaveChangesAsync(cancellationToken);
    }

    private static void PersistPendingAuditsSync(DbContext? context)
    {
        var logs = FinalizePendingLogs(context);
        if (context is null || logs is null || logs.Count == 0)
        {
            return;
        }

        context.Set<AuditLog>().AddRange(logs);
        context.SaveChanges();
    }

    private static void ClearPendingAudits(DbContext? context)
    {
        if (context is not null)
        {
            PendingByContext.Remove(context);
        }
    }

    private (long? UserId, string? Username, string? IpAddress, string? TraceId) ResolveActorContext()
    {
        var httpContext = httpContextAccessor.HttpContext;
        if (httpContext is null)
        {
            return (null, "System", null, null);
        }

        var user = httpContext.User;
        long? userId = null;
        if (long.TryParse(user?.FindFirstValue("account_id"), out var parsedId))
        {
            userId = parsedId;
        }

        var username = user?.FindFirstValue(ClaimTypes.Name)
            ?? user?.Identity?.Name
            ?? (userId.HasValue ? $"User#{userId}" : "System");

        var ipAddress = httpContext.Connection.RemoteIpAddress?.ToString();
        var traceId = httpContext.TraceIdentifier;

        return (userId, username, ipAddress, traceId);
    }

    private static string BuildEntityId(IEnumerable<PropertyEntry> keyProperties)
    {
        var parts = keyProperties
            .Select(p => p.CurrentValue?.ToString() ?? p.OriginalValue?.ToString() ?? string.Empty)
            .Where(v => !string.IsNullOrEmpty(v))
            .ToArray();

        return parts.Length switch
        {
            0 => "-",
            1 => parts[0],
            _ => string.Join(":", parts)
        };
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

    private sealed class PendingAuditEntry
    {
        public string EntityName { get; init; } = string.Empty;
        public string Action { get; init; } = string.Empty;
        public long? ActorUserId { get; init; }
        public string? ActorUsername { get; init; }
        public string? IpAddress { get; init; }
        public string? TraceId { get; init; }
        public List<PropertyEntry> KeyProperties { get; init; } = [];
        public Dictionary<string, object?> OldValues { get; init; } = new(StringComparer.Ordinal);
        public Dictionary<string, object?> NewValues { get; init; } = new(StringComparer.Ordinal);
        public List<string> ChangedColumns { get; init; } = [];
    }
}
