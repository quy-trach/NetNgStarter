using NetNgStarter.Application.Security.Accounts.DTOs;
using NetNgStarter.Application.Security.Accounts.Queries;
using NetNgStarter.Application.Security.Queries;

namespace NetNgStarter.Api.Endpoints.Security.Accounts.Queries;

public sealed class GetAccountsEndpoint(IMediator mediator)
    : EndpointWithoutRequest<IReadOnlyList<AccountSummaryDto>>
{
    public override void Configure()
    {
        Get("");
        Group<AccountsGroup>();
        Policies("Authenticated");
        Summary(summary =>
        {
            summary.Summary = "2.1. List user accounts and assigned roles";
            summary.Description = "Returns account names, display names, active status, and active roles. Password data is never returned.";
            summary.Response<IReadOnlyList<AccountSummaryDto>>(200, "Account list.", "application/json", default);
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

        var accounts = await mediator.Send(new GetAccountsQuery(), ct);
        await Send.OkAsync(accounts, ct);
    }
}
