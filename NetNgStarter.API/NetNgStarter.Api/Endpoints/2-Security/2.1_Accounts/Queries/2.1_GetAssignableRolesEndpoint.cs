using NetNgStarter.Application.Security.Accounts.DTOs;
using NetNgStarter.Application.Security.Accounts.Queries;
using NetNgStarter.Application.Security.Queries;

namespace NetNgStarter.Api.Endpoints.Security.Accounts.Queries;

public sealed class GetAssignableRolesEndpoint(IMediator mediator)
    : EndpointWithoutRequest<IReadOnlyList<AccountRoleDto>>
{
    public override void Configure()
    {
        Get("roles");
        Group<AccountsGroup>();
        Policies("Authenticated");
        Summary(summary =>
        {
            summary.Summary = "2.1. List active roles assignable to a new account";
            summary.Response<IReadOnlyList<AccountRoleDto>>(200, "Active roles.", "application/json", default);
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

        var roles = await mediator.Send(new GetAssignableRolesQuery(), ct);
        await Send.OkAsync(roles, ct);
    }
}
