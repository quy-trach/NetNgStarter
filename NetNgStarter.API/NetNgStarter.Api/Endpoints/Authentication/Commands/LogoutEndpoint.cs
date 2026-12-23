using NetNgStarter.Api.Endpoints.Authentication;
using NetNgStarter.Application.Accounts.Commands;

namespace NetNgStarter.Api.Endpoints.Authentication.Commands;

public sealed class LogoutEndpoint(IMediator mediator)
    : Endpoint<LogoutRequest>
{
    public override void Configure()
    {
        Post("logout");
        Group<AuthenticationGroup>();
        AllowAnonymous();
        Summary(summary =>
        {
            summary.Summary = "Sign out current session";
            summary.Description = "Revokes the supplied refresh token so it can no longer be used to obtain new access tokens.";
            summary.Response(204, "Session revoked.");
        });
    }

    public override async Task HandleAsync(LogoutRequest request, CancellationToken ct)
    {
        await mediator.Send(new LogoutCommand(request.RefreshToken), ct);
        await Send.NoContentAsync(ct);
    }
}
