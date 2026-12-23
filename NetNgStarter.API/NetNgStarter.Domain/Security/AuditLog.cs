namespace NetNgStarter.Domain.Security;

public partial class AuditLog
{
    public long AuditLogId { get; set; }

    public long? ActorUserId { get; set; }

    public string? ActorUsername { get; set; }

    public string Action { get; set; } = null!;

    public string EntityName { get; set; } = null!;

    public string EntityId { get; set; } = null!;

    public string? OldValues { get; set; }

    public string? NewValues { get; set; }

    public string? ChangedColumns { get; set; }

    public string? IpAddress { get; set; }

    public string? TraceId { get; set; }

    public DateTime CreatedAtUtc { get; set; }
}
