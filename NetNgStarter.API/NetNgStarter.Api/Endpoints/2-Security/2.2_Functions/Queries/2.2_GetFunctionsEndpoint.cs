using NetNgStarter.Application.Security.Functions.DTOs;
using NetNgStarter.Application.Security.Functions.Queries;
using NetNgStarter.Application.Security.Queries;

namespace NetNgStarter.Api.Endpoints.Security.Functions.Queries;

public sealed class GetFunctionsEndpoint(IMediator mediator)
    : EndpointWithoutRequest<IReadOnlyList<FunctionCatalogItemDto>>
{
    public override void Configure()
    {
        Get("");
        Group<FunctionsGroup>();
        Policies("Authenticated");
        Summary(summary =>
        {
            summary.Summary = "2.2. List function catalog";
            summary.Description = "Returns all active and inactive functions for system administrators.";
            summary.Response<IReadOnlyList<FunctionCatalogItemDto>>(200, "Function catalog.", "application/json", default);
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

        var functions = await mediator.Send(new GetFunctionCatalogQuery(), ct);
        await Send.OkAsync(functions, ct);
    }
}
