using NetNgStarter.Api.Endpoints.Authentication;
using NetNgStarter.Api.Security;
using NetNgStarter.Application.Accounts.Commands;

namespace NetNgStarter.Api.Endpoints.Authentication.Commands;

public sealed class RevokeAllSessionsEndpoint(IMediator mediator)
    : EndpointWithoutRequest
{
    public override void Configure()
    {
        Post("revoke-all");
        Group<AuthenticationGroup>();
        Policies("Authenticated");
        Summary(summary =>
        {
            summary.Summary = "Sign out all sessions";
            summary.Description = "Revokes all active refresh tokens belonging to the currently authenticated user.";
            summary.Response(204, "All sessions revoked.");
            summary.Response(401, "Unauthorized.");
        });
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var appUserId = User.GetAppUserId();
        await mediator.Send(new RevokeAllSessionsCommand(appUserId), ct);
        await Send.NoContentAsync(ct);
    }
}
