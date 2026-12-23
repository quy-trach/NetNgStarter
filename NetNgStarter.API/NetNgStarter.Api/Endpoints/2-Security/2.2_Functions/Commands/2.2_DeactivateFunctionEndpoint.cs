using NetNgStarter.Application.Security.Functions.Commands;
using NetNgStarter.Application.Security.Functions.DTOs;
using NetNgStarter.Application.Security.Queries;

namespace NetNgStarter.Api.Endpoints.Security.Functions.Commands;

public sealed class DeactivateFunctionEndpoint(IMediator mediator)
    : EndpointWithoutRequest
{
    public override void Configure()
    {
        Delete("{functionId:int}");
        Group<FunctionsGroup>();
        Policies("Authenticated");
        Summary(summary =>
        {
            summary.Summary = "2.2. Deactivate a function";
            summary.Description = "Soft-deactivates a function. Active system functions and functions with active children cannot be deactivated.";
            summary.Response(204, "Function deactivated.");
            summary.Response(403, "System administrator access is required.", "application/json");
            summary.Response(404, "Function not found.", "application/json");
            summary.Response(409, "The function cannot be deactivated in its current state.", "application/json");
        });
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var actorUserId = User.GetAccountId();
        if (!await mediator.Send(new IsSystemAdministratorQuery(actorUserId), ct))
        {
            await Send.ForbiddenAsync(ct);
            return;
        }

        var result = await mediator.Send(
            new DeactivateFunctionCommand(Route<int>("functionId"), actorUserId),
            ct);

        if (result.Status == FunctionMutationStatus.NotFound)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        if (result.Status == FunctionMutationStatus.Conflict)
        {
            HttpContext.Response.StatusCode = StatusCodes.Status409Conflict;
            await HttpContext.Response.WriteAsJsonAsync(
                new { message = result.Error ?? "security.functions.messages.deactivateConflict" },
                ct);
            return;
        }

        await Send.NoContentAsync(ct);
    }
}
