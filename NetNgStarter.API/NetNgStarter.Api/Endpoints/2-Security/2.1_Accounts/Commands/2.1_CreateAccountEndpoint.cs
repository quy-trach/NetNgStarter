using NetNgStarter.Application.Security.Accounts.Commands;
using NetNgStarter.Application.Security.Accounts.DTOs;
using NetNgStarter.Application.Security.Queries;

namespace NetNgStarter.Api.Endpoints.Security.Accounts.Commands;

public sealed class CreateAccountEndpoint(IMediator mediator)
    : Endpoint<CreateAccountRequest, AccountSummaryDto>
{
    public override void Configure()
    {
        Post("");
        Group<AccountsGroup>();
        Policies("Authenticated");
        Summary(summary =>
        {
            summary.Summary = "2.1. Create a user account";
            summary.Description = "Creates an active account and assigns selected active roles. Passwords are stored as hashes and never returned.";
            summary.Response<AccountSummaryDto>(201, "Account created.", "application/json", default);
            summary.Response(400, "Account details or selected roles are invalid.", "application/json");
            summary.Response(403, "System administrator access is required.", "application/json");
            summary.Response(409, "The username already exists.", "application/json");
        });
    }

    public override async Task HandleAsync(CreateAccountRequest request, CancellationToken ct)
    {
        var actorUserId = User.GetAccountId();
        if (!await mediator.Send(new IsSystemAdministratorQuery(actorUserId), ct))
        {
            await Send.ForbiddenAsync(ct);
            return;
        }

        var result = await mediator.Send(
            new CreateAccountCommand(request.ToCommand(), actorUserId),
            ct);

        if (result.Status == AccountMutationStatus.Conflict)
        {
            await SendErrorAsync(StatusCodes.Status409Conflict, "security.accounts.messages.usernameConflict", ct);
            return;
        }

        if (result.Status == AccountMutationStatus.InvalidRoles || result.Account is null)
        {
            await SendErrorAsync(StatusCodes.Status400BadRequest, "security.accounts.messages.roleRequired", ct);
            return;
        }

        HttpContext.Response.Headers.Location = "/api/2.1/accounts";
        await Send.ResponseAsync(result.Account, StatusCodes.Status201Created, ct);
    }

    private async Task SendErrorAsync(int statusCode, string message, CancellationToken cancellationToken)
    {
        HttpContext.Response.StatusCode = statusCode;
        await HttpContext.Response.WriteAsJsonAsync(new { message }, cancellationToken);
    }
}
