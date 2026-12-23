using NetNgStarter.Application.Security.Accounts.DTOs;
using NetNgStarter.Application.Security.Accounts.Queries;
using NetNgStarter.Application.Security.Queries;

namespace NetNgStarter.Api.Endpoints.Security.Accounts.Queries;

public sealed class GetAccountByIdEndpoint(IMediator mediator)
    : EndpointWithoutRequest<AccountDetailDto>
{
    public override void Configure()
    {
        Get("{id:long}");
        Group<AccountsGroup>();
        Policies("Authenticated");
        Summary(summary =>
        {
            summary.Summary = "2.1. Get account details";
            summary.Description = "Returns detailed account information including roles, creator, and timestamps. Password is never returned.";
            summary.Response<AccountDetailDto>(200, "Account details.", "application/json", default);
            summary.Response(403, "System administrator access is required.", "application/json");
            summary.Response(404, "Account not found.", "application/json");
        });
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        if (!await mediator.Send(new IsSystemAdministratorQuery(User.GetAccountId()), ct))
        {
            await Send.ForbiddenAsync(ct);
            return;
        }

        var accountId = Route<long>("id");
        var account = await mediator.Send(new GetAccountByIdQuery(accountId), ct);
        if (account is null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        await Send.OkAsync(account, ct);
    }
}
