using NetNgStarter.Application.Security.AuditLogs.Queries;
using NetNgStarter.Application.Security.Queries;

namespace NetNgStarter.Api.Endpoints.Security.AuditLogs.Queries;

public sealed class GetAuditLogEntitiesEndpoint(IMediator mediator)
    : EndpointWithoutRequest<IReadOnlyList<string>>
{
    public override void Configure()
    {
        Get("entities");
        Group<AuditLogsGroup>();
        Policies("Authenticated");
        Summary(summary =>
        {
            summary.Summary = "2.3. List distinct audited entity names";
            summary.Description = "Returns distinct entity names recorded in AuditLogs for filter dropdowns.";
            summary.Response<IReadOnlyList<string>>(200, "Distinct entity names.", "application/json", default);
            summary.Response(403, "System administrator access is required.", "application/json");
        });
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        if (!await mediator.Send(new IsSystemAdministratorQuery(User.GetAccountId()), ct))
        {
            await Send.ForbiddenAsync(ct);
            return;
        }

        var entities = await mediator.Send(new GetAuditLogEntityNamesQuery(), ct);
        await Send.OkAsync(entities, ct);
    }
}
