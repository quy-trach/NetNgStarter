using NetNgStarter.Api.Endpoints.Security.Shared;
using NetNgStarter.Application.Security.Accounts.DTOs;
using NetNgStarter.Application.Security.Accounts.Queries;

namespace NetNgStarter.Api.Endpoints.Security.Accounts.Queries;

public sealed class GetMyPermissionsEndpoint(IMediator mediator)
    : EndpointWithoutRequest<UserEffectivePermissionsDto>
{
    public override void Configure()
    {
        Get("my-permissions");
        Group<AccountsGroup>();
        Policies("Authenticated");
        Summary(summary =>
        {
            summary.Summary = "2.1. Get current authenticated user's effective permissions";
            summary.Description = "Returns the effective permission flags (View, Create, Update, Delete, Export) for all functions for the caller.";
            summary.Response<UserEffectivePermissionsDto>(200, "User effective permissions.", "application/json");
        });
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var actorUserId = User.GetAccountId();
        var permissions = await mediator.Send(new GetUserEffectivePermissionsQuery(actorUserId), ct);
        await Send.OkAsync(permissions, ct);
    }
}
