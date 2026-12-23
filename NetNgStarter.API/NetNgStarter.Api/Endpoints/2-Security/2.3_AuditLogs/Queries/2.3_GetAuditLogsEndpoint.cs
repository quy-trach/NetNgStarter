using System.Globalization;
using NetNgStarter.Application.Common.Models;
using NetNgStarter.Application.Security.AuditLogs.DTOs;
using NetNgStarter.Application.Security.AuditLogs.Queries;
using NetNgStarter.Application.Security.Queries;

namespace NetNgStarter.Api.Endpoints.Security.AuditLogs.Queries;

public sealed class GetAuditLogsEndpoint(IMediator mediator)
    : Endpoint<GetAuditLogsRequest, PagedResult<AuditLogDto>>
{
    public override void Configure()
    {
        Get("");
        Group<AuditLogsGroup>();
        Policies("Authenticated");
        Summary(summary =>
        {
            summary.Summary = "2.3. List audit logs (paginated & filtered)";
            summary.Description = "Returns automatic EF Core change-tracking audit logs with optional filtering by keyword, entity, action, and UTC date range.";
            summary.Response<PagedResult<AuditLogDto>>(200, "Paginated audit logs.", "application/json", default);
            summary.Response(403, "System administrator access is required.", "application/json");
        });
    }

    public override async Task HandleAsync(GetAuditLogsRequest request, CancellationToken ct)
    {
        if (!await mediator.Send(new IsSystemAdministratorQuery(User.GetAccountId()), ct))
        {
            await Send.ForbiddenAsync(ct);
            return;
        }

        DateTime? fromUtc = null;
        if (!string.IsNullOrWhiteSpace(request.FromDate) &&
            DateOnly.TryParseExact(request.FromDate.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedFrom))
        {
            fromUtc = parsedFrom.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        }

        DateTime? toUtcExclusive = null;
        if (!string.IsNullOrWhiteSpace(request.ToDate) &&
            DateOnly.TryParseExact(request.ToDate.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedTo))
        {
            toUtcExclusive = parsedTo.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        }

        var filter = new AuditLogFilterDto(
            request.Keyword,
            request.EntityName,
            request.Action,
            fromUtc,
            toUtcExclusive,
            request.PageNumber,
            request.PageSize);

        var result = await mediator.Send(new GetAuditLogsQuery(filter), ct);
        await Send.OkAsync(result, ct);
    }
}
