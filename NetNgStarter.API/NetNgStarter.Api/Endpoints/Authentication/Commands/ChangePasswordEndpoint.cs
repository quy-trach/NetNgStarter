using NetNgStarter.Api.Endpoints.Authentication;
using NetNgStarter.Api.Security;
using NetNgStarter.Application.Accounts.Commands;
using NetNgStarter.Application.Accounts.DTOs;

namespace NetNgStarter.Api.Endpoints.Authentication.Commands;

public sealed class ChangePasswordEndpoint(IMediator mediator)
    : Endpoint<ChangePasswordRequest, LoginResponse>
{
    public override void Configure()
    {
        Post("change-password");
        Group<AuthenticationGroup>();
        Policies("Authenticated");
        Throttle(hitLimit: 10, durationSeconds: 60);
        Summary(summary =>
        {
            summary.Summary = "Change current user's password";
            summary.Description = "Verifies current password, updates password hash, revokes prior sessions, and returns a fresh token pair.";
            summary.Response<LoginResponse>(200, "Password changed successfully.", "application/json", default);
            summary.Response(400, "Invalid current password or validation failure.", "application/json");
            summary.Response(401, "Unauthorized.");
            summary.Response(429, "Too many attempts. Please try again later.", "application/json");
        });
    }

    public override async Task HandleAsync(ChangePasswordRequest request, CancellationToken ct)
    {
        var appUserId = User.GetAppUserId();
        var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
        var userAgent = HttpContext.Request.Headers.UserAgent.ToString();

        var result = await mediator.Send(
            new ChangePasswordCommand(
                appUserId,
                request.CurrentPassword,
                request.NewPassword,
                ipAddress,
                userAgent),
            ct);

        if (!result.Succeeded || result.Session is null)
        {
            HttpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
            await HttpContext.Response.WriteAsJsonAsync(
                new { message = result.Error ?? "common.errors.saveFailed" },
                ct);
            return;
        }

        await Send.OkAsync(result.Session, ct);
    }
}
