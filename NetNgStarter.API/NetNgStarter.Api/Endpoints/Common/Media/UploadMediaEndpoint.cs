using Microsoft.AspNetCore.Http;
using NetNgStarter.Application.Common.Interfaces;

namespace NetNgStarter.Api.Endpoints.Common.Media;

public sealed class UploadMediaRequest
{
    public IFormFile? File { get; set; }
    public string? Folder { get; set; }
}

public sealed class UploadMediaResponse
{
    public string Url { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long Size { get; set; }
    public string Folder { get; set; } = string.Empty;
}

public sealed class UploadMediaEndpoint(IStorageService storageService)
    : Endpoint<UploadMediaRequest, UploadMediaResponse>
{
    public override void Configure()
    {
        Post("upload");
        Group<MediaGroup>();
        Policies("Authenticated");
        AllowFileUploads();
        Throttle(hitLimit: 30, durationSeconds: 60);
        Summary(summary =>
        {
            summary.Summary = "Upload media file (image/document)";
            summary.Description = "Uploads a media file (JPEG, PNG, WebP, PDF) to the storage provider under a designated folder.";
            summary.Response<UploadMediaResponse>(200, "Media uploaded successfully.", "application/json", default);
            summary.Response(400, "Invalid file format or file too large.", "application/json");
        });
    }

    public override async Task HandleAsync(UploadMediaRequest request, CancellationToken ct)
    {
        var file = request.File ?? (Files.Count > 0 ? Files[0] : null);
        if (file is null || file.Length == 0)
        {
            await SendErrorAsync(StatusCodes.Status400BadRequest, "common.errors.fileRequired", ct);
            return;
        }

        const long maxFileSize = 10 * 1024 * 1024; // 10 MB
        if (file.Length > maxFileSize)
        {
            await SendErrorAsync(StatusCodes.Status400BadRequest, "common.errors.fileTooLarge", ct);
            return;
        }

        var rawFolder = !string.IsNullOrWhiteSpace(request.Folder)
            ? request.Folder
            : HttpContext.Request.Query["folder"].FirstOrDefault()
              ?? (HttpContext.Request.HasFormContentType && HttpContext.Request.Form.TryGetValue("folder", out var formFolder) ? formFolder.ToString() : null);

        var folder = string.IsNullOrWhiteSpace(rawFolder) ? "general" : rawFolder.Trim();

        try
        {
            await using var stream = file.OpenReadStream();
            var result = await storageService.UploadAsync(
                stream,
                file.FileName,
                file.ContentType,
                folder,
                ct);

            await Send.ResponseAsync(new UploadMediaResponse
            {
                Url = result.Url,
                FileName = result.FileName,
                ContentType = result.ContentType,
                Size = result.Size,
                Folder = result.Folder
            }, StatusCodes.Status200OK, ct);
        }
        catch (InvalidOperationException)
        {
            await SendErrorAsync(StatusCodes.Status400BadRequest, "common.errors.invalidFileFormat", ct);
        }
        catch (Exception)
        {
            await SendErrorAsync(StatusCodes.Status500InternalServerError, "common.errors.serverError", ct);
        }
    }

    private async Task SendErrorAsync(int statusCode, string message, CancellationToken cancellationToken)
    {
        HttpContext.Response.StatusCode = statusCode;
        await HttpContext.Response.WriteAsJsonAsync(new { message }, cancellationToken);
    }
}
