using NetNgStarter.Api.Endpoints.Authentication;
using NetNgStarter.Application.Accounts.Commands;
using NetNgStarter.Application.Accounts.DTOs;

namespace NetNgStarter.Api.Endpoints.Authentication.Commands;

public sealed class RefreshTokenEndpoint(IMediator mediator)
    : Endpoint<RefreshTokenRequest, LoginResponse>
{
    public override void Configure()
    {
        Post("refresh");
        Group<AuthenticationGroup>();
        AllowAnonymous();
        Throttle(hitLimit: 20, durationSeconds: 60);
        Summary(summary =>
        {
            summary.Summary = "Refresh access token";
            summary.Description = "Rotates a valid refresh token and issues a new JWT access token and refresh token pair. Reusing a revoked token invalidates the entire session family.";
            summary.Response<LoginResponse>(200, "Token refreshed successfully.", "application/json", default);
            summary.Response(401, "Invalid, expired, or revoked refresh token.", "application/json");
            summary.Response(429, "Too many refresh attempts. Please try again later.", "application/json");
        });
    }

    public override async Task HandleAsync(RefreshTokenRequest request, CancellationToken ct)
    {
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        var userAgent = HttpContext.Request.Headers.UserAgent.ToString();

        var response = await mediator.Send(
            new RefreshTokenCommand(request.RefreshToken, ipAddress, userAgent),
            ct);

        if (response is null)
        {
            await Send.UnauthorizedAsync(ct);
            return;
        }

        await Send.OkAsync(response, ct);
    }
}
