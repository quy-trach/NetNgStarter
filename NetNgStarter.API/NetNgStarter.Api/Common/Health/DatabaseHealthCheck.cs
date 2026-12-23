using System.Diagnostics;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NetNgStarter.Infrastructure.Data;

namespace NetNgStarter.Api.Common.Health;

public sealed class DatabaseHealthCheck(NetNgStarterDbContext dbContext) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var sw = Stopwatch.StartNew();
        try
        {
            var canConnect = await dbContext.Database.CanConnectAsync(cancellationToken);
            sw.Stop();

            var data = new Dictionary<string, object>
            {
                ["responseTimeMs"] = Math.Round(sw.Elapsed.TotalMilliseconds, 1)
            };

            return canConnect
                ? HealthCheckResult.Healthy("SQL Server connection is healthy.", data)
                : HealthCheckResult.Unhealthy("Unable to connect to SQL Server.", data: data);
        }
        catch (Exception ex)
        {
            sw.Stop();
            return HealthCheckResult.Unhealthy(
                "SQL Server health check failed.",
                ex,
                new Dictionary<string, object>
                {
                    ["responseTimeMs"] = Math.Round(sw.Elapsed.TotalMilliseconds, 1)
                });
        }
    }
}
