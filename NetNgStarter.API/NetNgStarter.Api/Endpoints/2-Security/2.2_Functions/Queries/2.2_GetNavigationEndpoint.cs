using NetNgStarter.Application.Security.Accounts.Queries;
using NetNgStarter.Application.Security.Functions.DTOs;
using NetNgStarter.Application.Security.Functions.Queries;
using NetNgStarter.Application.Security.Queries;

namespace NetNgStarter.Api.Endpoints.Security.Functions.Queries;

public sealed class GetNavigationEndpoint(IMediator mediator)
    : EndpointWithoutRequest<IReadOnlyList<FunctionCatalogItemDto>>
{
    public override void Configure()
    {
        Get("navigation");
        Group<FunctionsGroup>();
        Policies("Authenticated");
        Summary(summary =>
        {
            summary.Summary = "2.2. Load active navigation from the function catalog";
            summary.Description = "Returns active NetNgStarter menu functions in display order.";
            summary.Response<IReadOnlyList<FunctionCatalogItemDto>>(200, "Active navigation functions.", "application/json", default);
        });
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var functions = await mediator.Send(new GetFunctionCatalogQuery(ActiveOnly: true), ct);
        var actorUserId = User.GetAccountId();

        var userAuth = await mediator.Send(new GetUserAuthorizationsQuery(actorUserId), ct);
        if (userAuth is null)
        {
            await Send.OkAsync(Array.Empty<FunctionCatalogItemDto>(), ct);
            return;
        }

        var allowedFeatureIds = userAuth.Modules
            .SelectMany(m => m.Features.Where(f => f.CanView).Select(f => f.FunctionId))
            .ToHashSet();

        var allowedModuleIds = userAuth.Modules
            .Where(m => m.CanView || m.Features.Any(f => f.CanView))
            .Select(m => m.FunctionId)
            .ToHashSet();

        var filtered = functions
            .Where(f => (f.ParentFunctionId == null && allowedModuleIds.Contains(f.FunctionId))
                     || (f.ParentFunctionId != null && allowedFeatureIds.Contains(f.FunctionId)))
            .ToArray();

        await Send.OkAsync(filtered, ct);
    }
}
