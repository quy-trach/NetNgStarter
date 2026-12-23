namespace NetNgStarter.Application.Security.AuditLogs.DTOs;

public sealed record AuditLogFilterDto(
    string? Keyword,
    string? EntityName,
    string? Action,
    DateTime? FromUtc,
    DateTime? ToUtcExclusive,
    int PageNumber = 1,
    int PageSize = 20);

public sealed record AuditLogDto(
    long AuditLogId,
    long? ActorUserId,
    string? ActorUsername,
    string Action,
    string EntityName,
    string EntityId,
    string? OldValues,
    string? NewValues,
    string? ChangedColumns,
    string? IpAddress,
    string? TraceId,
    DateTime CreatedAtUtc);
