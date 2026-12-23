using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace NetNgStarter.Api.Endpoints;

public sealed class HealthEndpoint(HealthCheckService healthCheckService)
    : EndpointWithoutRequest<HealthResponse>
{
    public override void Configure()
    {
        Get("/health");
        AllowAnonymous();
        Description(b => b.WithTags("00. System Health"));
        Summary(summary =>
        {
            summary.Summary = "System health check";
            summary.Description = "Verifies API and SQL Server database connectivity.";
            summary.Response<HealthResponse>(200, "Service and database are healthy.", "application/json", default);
            summary.Response<HealthResponse>(503, "Service or database is unhealthy.", "application/json", default);
        });
    }

    public override async Task HandleAsync(CancellationToken cancellationToken)
    {
        var report = await healthCheckService.CheckHealthAsync(cancellationToken);

        var checks = report.Entries.ToDictionary(
            entry => entry.Key,
            entry => new HealthCheckEntryDto(
                Status: entry.Value.Status.ToString(),
                DurationMs: Math.Round(entry.Value.Duration.TotalMilliseconds, 1),
                Description: entry.Value.Description));

        var response = new HealthResponse(
            Status: report.Status.ToString(),
            TotalDurationMs: Math.Round(report.TotalDuration.TotalMilliseconds, 1),
            TimestampUtc: DateTime.UtcNow,
            Checks: checks);

        var statusCode = report.Status == HealthStatus.Healthy
            ? StatusCodes.Status200OK
            : StatusCodes.Status503ServiceUnavailable;

        await Send.ResponseAsync(response, statusCode, cancellationToken);
    }
}

public sealed record HealthCheckEntryDto(
    string Status,
    double DurationMs,
    string? Description);

public sealed record HealthResponse(
    string Status,
    double TotalDurationMs,
    DateTime TimestampUtc,
    Dictionary<string, HealthCheckEntryDto> Checks);
