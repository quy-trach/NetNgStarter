namespace NetNgStarter.Api.Endpoints.Security.AuditLogs;

public sealed class AuditLogsGroup : Group
{
    public AuditLogsGroup()
    {
        Configure("api/2.3/audit-logs", ep =>
        {
            ep.Description(b => b.WithTags("02. Security - 2.3 Audit Logs"));
        });
    }
}
