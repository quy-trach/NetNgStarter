using NetNgStarter.Application.Common.Models;

namespace NetNgStarter.Application.Common.Interfaces;

public interface IStorageService
{
    Task<FileUploadResult> UploadAsync(
        Stream fileStream,
        string originalFileName,
        string contentType,
        string folder,
        CancellationToken cancellationToken = default);

    Task<bool> DeleteAsync(
        string? relativeOrPublicUrl,
        CancellationToken cancellationToken = default);
}
