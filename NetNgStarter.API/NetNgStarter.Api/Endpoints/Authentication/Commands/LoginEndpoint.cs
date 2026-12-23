using NetNgStarter.Api.Endpoints.Authentication;
using NetNgStarter.Application.Accounts.Commands;
using NetNgStarter.Application.Accounts.DTOs;

namespace NetNgStarter.Api.Endpoints.Authentication.Commands;

public sealed class LoginEndpoint(IMediator mediator)
    : Endpoint<LoginRequest, LoginResponse>
{
    public override void Configure()
    {
        Post("login");
        Group<AuthenticationGroup>();
        AllowAnonymous();
        Throttle(hitLimit: 5, durationSeconds: 60);
        Summary(summary =>
        {
            summary.Summary = "User login";
            summary.Description = "Authenticates user credentials and returns a JWT access token and rotating refresh token.";
            summary.Response<LoginResponse>(200, "Login successful.", "application/json", default);
            summary.Response(401, "Invalid username or password.", "application/json");
            summary.Response(429, "Too many login attempts. Please try again later.", "application/json");
        });
    }

    public override async Task HandleAsync(LoginRequest request, CancellationToken ct)
    {
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        var userAgent = HttpContext.Request.Headers.UserAgent.ToString();

        var response = await mediator.Send(
            new LoginCommand(request.Username, request.Password, ipAddress, userAgent),
            ct);

        if (response is null)
        {
            await Send.UnauthorizedAsync(ct);
            return;
        }

        await Send.OkAsync(response, ct);
    }
}
