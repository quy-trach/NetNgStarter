using NetNgStarter.Api.Endpoints.Security.Shared;
using NetNgStarter.Application.Common.Interfaces;
using NetNgStarter.Application.Security.Permissions;
using NetNgStarter.Application.Security.Queries;

namespace NetNgStarter.Api.Endpoints.Common.Media;

public sealed class DeleteMediaRequest
{
    public string? Url { get; set; }
}

public sealed class DeleteMediaEndpoint(
    IStorageService storageService,
    IMediator mediator)
    : Endpoint<DeleteMediaRequest>
{
    public override void Configure()
    {
        Delete("");
        Group<MediaGroup>();
        Policies("Authenticated");
        Throttle(hitLimit: 10, durationSeconds: 60);
        Summary(summary =>
        {
            summary.Summary = "Delete media file";
            summary.Description = "Deletes a stored media file by relative or public URL. Requires admin or update/delete permission.";
            summary.Response(204, "Media file deleted successfully.");
            summary.Response(403, "Access denied.");
        });
    }

    public override async Task HandleAsync(DeleteMediaRequest request, CancellationToken ct)
    {
        var actorUserId = User.GetAccountId();
        var allowed = await mediator.Send(new IsSystemAdministratorQuery(actorUserId), ct)
            || await mediator.HasPermissionAsync(actorUserId, "ADMIN_USERS", PermissionAction.Update, ct)
            || await mediator.HasPermissionAsync(actorUserId, "ADMIN_USERS", PermissionAction.Delete, ct);

        if (!allowed)
        {
            await Send.ForbiddenAsync(ct);
            return;
        }

        if (!string.IsNullOrWhiteSpace(request.Url))
        {
            await storageService.DeleteAsync(request.Url, ct);
        }

        await Send.NoContentAsync(ct);
    }
}
