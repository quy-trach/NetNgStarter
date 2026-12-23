namespace NetNgStarter.Application.Common.Models;

public sealed record FileUploadResult(
    string Url,
    string FileName,
    string ContentType,
    long Size,
    string Folder);
