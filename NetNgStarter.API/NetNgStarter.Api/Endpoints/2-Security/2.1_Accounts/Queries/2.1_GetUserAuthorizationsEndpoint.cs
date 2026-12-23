using NetNgStarter.Application.Security.Accounts.DTOs;
using NetNgStarter.Application.Security.Accounts.Queries;
using NetNgStarter.Application.Security.Queries;

namespace NetNgStarter.Api.Endpoints.Security.Accounts.Queries;

public sealed class GetUserAuthorizationsEndpoint(IMediator mediator)
    : EndpointWithoutRequest<UserAuthorizationResponseDto>
{
    public override void Configure()
    {
        Get("{id:long}/authorizations");
        Group<AccountsGroup>();
        Policies("Authenticated");
        Summary(summary =>
        {
            summary.Summary = "2.1. Get account function authorizations";
            summary.Description = "Returns the hierarchical tree of modules and features with permission status for a given account.";
            summary.Response<UserAuthorizationResponseDto>(200, "Account function permissions tree.", "application/json", default);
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
        var result = await mediator.Send(new GetUserAuthorizationsQuery(accountId), ct);
        if (result is null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        await Send.OkAsync(result, ct);
    }
}
