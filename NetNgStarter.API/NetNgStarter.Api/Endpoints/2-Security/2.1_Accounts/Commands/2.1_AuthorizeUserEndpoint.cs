using NetNgStarter.Application.Security.Accounts.Commands;
using NetNgStarter.Application.Security.Queries;

namespace NetNgStarter.Api.Endpoints.Security.Accounts.Commands;

public sealed class AuthorizeUserEndpoint(IMediator mediator)
    : Endpoint<AuthorizeUserRequest>
{
    public override void Configure()
    {
        Post("{id:long}/authorizations");
        Group<AccountsGroup>();
        Policies("Authenticated");
        Summary(summary =>
        {
            summary.Summary = "2.1. Authorize an account with function permissions";
            summary.Description = "Saves the assigned function permissions for the given account.";
            summary.Response(200, "Permissions updated successfully.", "application/json");
            summary.Response(400, "Invalid function IDs.", "application/json");
            summary.Response(403, "System administrator access is required.", "application/json");
            summary.Response(404, "Account not found.", "application/json");
        });
    }

    public override async Task HandleAsync(AuthorizeUserRequest request, CancellationToken ct)
    {
        var actorUserId = User.GetAccountId();
        if (!await mediator.Send(new IsSystemAdministratorQuery(actorUserId), ct))
        {
            await Send.ForbiddenAsync(ct);
            return;
        }

        var accountId = Route<long>("id");
        var result = await mediator.Send(
            new AuthorizeUserCommand(accountId, request.FunctionIds, request.Actions, actorUserId),
            ct);

        if (!result.Success)
        {
            if (result.Error == "AccountNotFound")
            {
                await Send.NotFoundAsync(ct);
                return;
            }

            HttpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
            await HttpContext.Response.WriteAsJsonAsync(new { message = result.Error ?? "security.accounts.messages.authorizationsSaveFailed" }, ct);
            return;
        }

        await Send.OkAsync(new { success = true, message = "security.accounts.messages.authorizationsSaved" }, ct);
    }
}
