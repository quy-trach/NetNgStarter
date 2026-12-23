using NetNgStarter.Application.Security.AuditLogs.DTOs;

namespace NetNgStarter.Application.Security.AuditLogs.Services;

public interface IAuditLogStore
{
    Task<PagedResult<AuditLogDto>> GetAuditLogsAsync(
        AuditLogFilterDto filter,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<string>> GetEntityNamesAsync(
        CancellationToken cancellationToken);
}
