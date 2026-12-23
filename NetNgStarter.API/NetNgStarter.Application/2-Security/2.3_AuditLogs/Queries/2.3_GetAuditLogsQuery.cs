using NetNgStarter.Application.Security.AuditLogs.DTOs;
using NetNgStarter.Application.Security.AuditLogs.Services;

namespace NetNgStarter.Application.Security.AuditLogs.Queries;

public sealed record GetAuditLogsQuery(AuditLogFilterDto Filter)
    : IRequest<PagedResult<AuditLogDto>>;

public sealed class GetAuditLogsHandler(IAuditLogStore auditLogStore)
    : IRequestHandler<GetAuditLogsQuery, PagedResult<AuditLogDto>>
{
    public Task<PagedResult<AuditLogDto>> Handle(
        GetAuditLogsQuery request,
        CancellationToken cancellationToken) =>
        auditLogStore.GetAuditLogsAsync(request.Filter, cancellationToken);
}

public sealed record GetAuditLogEntityNamesQuery
    : IRequest<IReadOnlyList<string>>;

public sealed class GetAuditLogEntityNamesHandler(IAuditLogStore auditLogStore)
    : IRequestHandler<GetAuditLogEntityNamesQuery, IReadOnlyList<string>>
{
    public Task<IReadOnlyList<string>> Handle(
        GetAuditLogEntityNamesQuery request,
        CancellationToken cancellationToken) =>
        auditLogStore.GetEntityNamesAsync(cancellationToken);
}
