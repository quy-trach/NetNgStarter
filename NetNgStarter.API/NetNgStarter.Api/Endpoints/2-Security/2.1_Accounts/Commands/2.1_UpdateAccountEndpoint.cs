using NetNgStarter.Application.Security.Accounts.Commands;
using NetNgStarter.Application.Security.Accounts.DTOs;
using NetNgStarter.Application.Security.Queries;

namespace NetNgStarter.Api.Endpoints.Security.Accounts.Commands;

public sealed class UpdateAccountEndpoint(IMediator mediator)
    : Endpoint<UpdateAccountRequest, AccountSummaryDto>
{
    public override void Configure()
    {
        Put("{id:long}");
        Group<AccountsGroup>();
        Policies("Authenticated");
        Summary(summary =>
        {
            summary.Summary = "2.1. Update a user account";
            summary.Description = "Updates account display name, active status, and assigned roles. Username is immutable.";
            summary.Response<AccountSummaryDto>(200, "Account updated.", "application/json", default);
            summary.Response(400, "Account details or selected roles are invalid.", "application/json");
            summary.Response(403, "System administrator access is required.", "application/json");
            summary.Response(404, "Account not found.", "application/json");
            summary.Response(409, "The account was changed by another request.", "application/json");
        });
    }

    public override async Task HandleAsync(UpdateAccountRequest request, CancellationToken ct)
    {
        var actorUserId = User.GetAccountId();
        if (!await mediator.Send(new IsSystemAdministratorQuery(actorUserId), ct))
        {
            await Send.ForbiddenAsync(ct);
            return;
        }

        var accountId = Route<long>("id");
        var result = await mediator.Send(
            new UpdateAccountCommand(accountId, request.ToCommand(), actorUserId),
            ct);

        if (result.Status == AccountMutationStatus.NotFound)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        if (result.Status == AccountMutationStatus.Conflict)
        {
            await SendErrorAsync(StatusCodes.Status409Conflict, result.Error ?? "security.accounts.messages.concurrencyConflict", ct);
            return;
        }

        if (result.Status == AccountMutationStatus.InvalidRoles || result.Status == AccountMutationStatus.Invalid || result.Account is null)
        {
            await SendErrorAsync(StatusCodes.Status400BadRequest, result.Error ?? "security.accounts.messages.roleRequired", ct);
            return;
        }

        await Send.OkAsync(result.Account, ct);
    }

    private async Task SendErrorAsync(int statusCode, string message, CancellationToken cancellationToken)
    {
        HttpContext.Response.StatusCode = statusCode;
        await HttpContext.Response.WriteAsJsonAsync(new { message }, cancellationToken);
    }
}
