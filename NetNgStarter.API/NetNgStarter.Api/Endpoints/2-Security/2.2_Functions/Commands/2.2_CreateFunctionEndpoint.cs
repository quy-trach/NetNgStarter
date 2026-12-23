using NetNgStarter.Application.Security.Functions.Commands;
using NetNgStarter.Application.Security.Functions.DTOs;
using NetNgStarter.Application.Security.Queries;

namespace NetNgStarter.Api.Endpoints.Security.Functions.Commands;

public sealed class CreateFunctionEndpoint(IMediator mediator)
    : Endpoint<CreateFunctionRequest, FunctionCatalogItemDto>
{
    public override void Configure()
    {
        Post("");
        Group<FunctionsGroup>();
        Policies("Authenticated");
        Summary(summary =>
        {
            summary.Summary = "2.2. Create a function";
            summary.Description = "Creates a function under an active root module, or creates a root module.";
            summary.Response<FunctionCatalogItemDto>(201, "Function created.", "application/json", default);
            summary.Response(400, "Invalid function data or parent.", "application/json");
            summary.Response(403, "System administrator access is required.", "application/json");
            summary.Response(409, "The function code already exists.", "application/json");
        });
    }

    public override async Task HandleAsync(CreateFunctionRequest request, CancellationToken ct)
    {
        var actorUserId = User.GetAccountId();
        if (!await mediator.Send(new IsSystemAdministratorQuery(actorUserId), ct))
        {
            await Send.ForbiddenAsync(ct);
            return;
        }

        var result = await mediator.Send(
            new CreateFunctionCommand(request.ToCommand(), actorUserId),
            ct);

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

        HttpContext.Response.Headers.Location = $"/api/2.2/functions/{result.Function.FunctionId}";
        await Send.ResponseAsync(result.Function, StatusCodes.Status201Created, ct);
    }

    private async Task SendErrorAsync(int statusCode, string message, CancellationToken cancellationToken)
    {
        HttpContext.Response.StatusCode = statusCode;
        await HttpContext.Response.WriteAsJsonAsync(new { message }, cancellationToken);
    }
}
