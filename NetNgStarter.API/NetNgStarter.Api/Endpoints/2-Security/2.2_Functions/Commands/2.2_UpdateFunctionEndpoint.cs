using NetNgStarter.Application.Security.Functions.Commands;
using NetNgStarter.Application.Security.Functions.DTOs;
using NetNgStarter.Application.Security.Queries;

namespace NetNgStarter.Api.Endpoints.Security.Functions.Commands;

public sealed class UpdateFunctionEndpoint(IMediator mediator)
    : Endpoint<UpdateFunctionRequest, FunctionCatalogItemDto>
{
    public override void Configure()
    {
        Put("{functionId:int}");
        Group<FunctionsGroup>();
        Policies("Authenticated");
        Summary(summary =>
        {
            summary.Summary = "2.2. Update a function";
            summary.Description = "Updates function labels, parent, type, route, icon, order, and active state.";
            summary.Response<FunctionCatalogItemDto>(200, "Function updated.", "application/json", default);
            summary.Response(400, "Invalid function data or parent.", "application/json");
            summary.Response(403, "System administrator access is required.", "application/json");
            summary.Response(404, "Function not found.", "application/json");
            summary.Response(409, "The function cannot be updated in its current state.", "application/json");
        });
    }

    public override async Task HandleAsync(UpdateFunctionRequest request, CancellationToken ct)
    {
        var actorUserId = User.GetAccountId();
        if (!await mediator.Send(new IsSystemAdministratorQuery(actorUserId), ct))
        {
            await Send.ForbiddenAsync(ct);
            return;
        }

        var result = await mediator.Send(
            new UpdateFunctionCommand(Route<int>("functionId"), request.ToCommand(), actorUserId),
            ct);

        if (result.Status == FunctionMutationStatus.NotFound)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        if (result.Status == FunctionMutationStatus.Conflict)
        {
            await SendErrorAsync(StatusCodes.Status409Conflict, result.Error ?? "security.functions.messages.saveConflict", ct);
            return;
        }

        if (result.Status == FunctionMutationStatus.Invalid || result.Function is null)
        {
            await SendErrorAsync(StatusCodes.Status400BadRequest, result.Error ?? "security.functions.messages.invalidFunction", ct);
            return;
        }

        await Send.OkAsync(result.Function, ct);
    }

    private async Task SendErrorAsync(int statusCode, string message, CancellationToken cancellationToken)
    {
        HttpContext.Response.StatusCode = statusCode;
        await HttpContext.Response.WriteAsJsonAsync(new { message }, cancellationToken);
    }
}
