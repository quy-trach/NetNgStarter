using NetNgStarter.Application.Common.Models;
using NetNgStarter.Application.Security.AuditLogs.DTOs;
using NetNgStarter.Application.Security.AuditLogs.Services;
using NetNgStarter.Infrastructure.Data;

namespace NetNgStarter.Infrastructure.Security.AuditLogs;

public sealed class AuditLogStore(NetNgStarterDbContext dbContext)
    : IAuditLogStore
{
    public async Task<PagedResult<AuditLogDto>> GetAuditLogsAsync(
        AuditLogFilterDto filter,
        CancellationToken cancellationToken)
    {
        var pageNumber = Math.Max(1, filter.PageNumber);
        var pageSize = Math.Clamp(filter.PageSize, 1, 100);

        var query = dbContext.AuditLogs.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filter.EntityName) &&
            !filter.EntityName.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            var entityName = filter.EntityName.Trim();
            query = query.Where(log => log.EntityName == entityName);
        }

        if (!string.IsNullOrWhiteSpace(filter.Action) &&
            !filter.Action.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            var action = filter.Action.Trim().ToUpperInvariant();
            query = query.Where(log => log.Action == action);
        }

        if (filter.FromUtc.HasValue)
        {
            query = query.Where(log => log.CreatedAtUtc >= filter.FromUtc.Value);
        }

        if (filter.ToUtcExclusive.HasValue)
        {
            query = query.Where(log => log.CreatedAtUtc < filter.ToUtcExclusive.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Keyword))
        {
            var keyword = filter.Keyword.Trim();
            query = query.Where(log =>
                (log.ActorUsername != null && log.ActorUsername.Contains(keyword)) ||
                log.EntityName.Contains(keyword) ||
                log.EntityId.Contains(keyword) ||
                (log.IpAddress != null && log.IpAddress.Contains(keyword)) ||
                (log.ChangedColumns != null && log.ChangedColumns.Contains(keyword)) ||
                (log.OldValues != null && log.OldValues.Contains(keyword)) ||
                (log.NewValues != null && log.NewValues.Contains(keyword)));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(log => log.CreatedAtUtc)
            .ThenByDescending(log => log.AuditLogId)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(log => new AuditLogDto(
                log.AuditLogId,
                log.ActorUserId,
                log.ActorUsername,
                log.Action,
                log.EntityName,
                log.EntityId,
                log.OldValues,
                log.NewValues,
                log.ChangedColumns,
                log.IpAddress,
                log.TraceId,
                log.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return new PagedResult<AuditLogDto>(items, totalCount, pageNumber, pageSize);
    }

    public async Task<IReadOnlyList<string>> GetEntityNamesAsync(
        CancellationToken cancellationToken) =>
        await dbContext.AuditLogs
            .AsNoTracking()
            .Select(log => log.EntityName)
            .Distinct()
            .OrderBy(name => name)
            .ToListAsync(cancellationToken);
}
