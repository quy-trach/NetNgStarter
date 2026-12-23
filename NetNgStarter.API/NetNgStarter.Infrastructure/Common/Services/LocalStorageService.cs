using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;
using NetNgStarter.Application.Common.Interfaces;
using NetNgStarter.Application.Common.Models;
using SkiaSharp;
using System.Text.RegularExpressions;

namespace NetNgStarter.Infrastructure.Common.Services;

public sealed partial class LocalStorageService(
    IWebHostEnvironment hostEnvironment,
    ILogger<LocalStorageService> logger) : IStorageService
{
    private const int MaxImageDimension = 1600;
    private const int WebpQuality = 82;

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp", ".pdf"
    };

    private static readonly HashSet<string> ImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };

    [GeneratedRegex(@"^[a-zA-Z0-9_\-]+$")]
    private static partial Regex SafeFolderRegex();

    public async Task<FileUploadResult> UploadAsync(
        Stream fileStream,
        string originalFileName,
        string contentType,
        string folder,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(fileStream);

        var sanitizedFolder = SanitizeFolder(folder);
        var ext = Path.GetExtension(originalFileName).ToLowerInvariant();

        if (string.IsNullOrEmpty(ext))
        {
            ext = contentType.ToLowerInvariant() switch
            {
                "image/jpeg" or "image/jpg" => ".jpg",
                "image/png" => ".png",
                "image/webp" => ".webp",
                "application/pdf" => ".pdf",
                _ => string.Empty
            };
        }

        if (string.IsNullOrEmpty(ext) || !AllowedExtensions.Contains(ext))
        {
            throw new InvalidOperationException($"Invalid or unsupported file extension: '{ext}'. Allowed extensions: {string.Join(", ", AllowedExtensions)}");
        }

        // Buffer into memory once so signature check & optional WebP optimization can read cleanly
        using var sourceBuffer = new MemoryStream();
        await fileStream.CopyToAsync(sourceBuffer, cancellationToken);
        sourceBuffer.Position = 0;

        ValidateFileSignature(sourceBuffer, ext);

        var finalExt = ext;
        var finalContentType = contentType;
        byte[] finalBytes = sourceBuffer.ToArray();

        if (ImageExtensions.Contains(ext))
        {
            if (TryOptimizeImageToWebp(finalBytes, out var optimizedBytes, out var wasResized))
            {
                var shouldUseOptimized = wasResized || ext != ".webp" || optimizedBytes.Length < finalBytes.Length;
                if (shouldUseOptimized)
                {
                    logger.LogInformation(
                        "Optimized uploaded image ({OrigExt}): {OrigKb:N1} KB -> {NewKb:N1} KB (WebP)",
                        ext,
                        finalBytes.Length / 1024.0,
                        optimizedBytes.Length / 1024.0);
                    finalBytes = optimizedBytes;
                    finalExt = ".webp";
                    finalContentType = "image/webp";
                }
            }
            else
            {
                logger.LogWarning("Could not optimize image '{FileName}' to WebP; saving original format.", originalFileName);
            }
        }

        var webRoot = hostEnvironment.WebRootPath;
        if (string.IsNullOrWhiteSpace(webRoot))
        {
            webRoot = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
        }

        var uploadsBase = Path.Combine(webRoot, "uploads");
        var targetDir = Path.Combine(uploadsBase, sanitizedFolder);

        if (!Directory.Exists(targetDir))
        {
            Directory.CreateDirectory(targetDir);
        }

        var safeFileName = $"{sanitizedFolder}_{Guid.NewGuid():N}{finalExt}";
        var destinationPath = Path.Combine(targetDir, safeFileName);

        await File.WriteAllBytesAsync(destinationPath, finalBytes, cancellationToken);

        var relativeUrl = $"/uploads/{sanitizedFolder}/{safeFileName}";
        logger.LogInformation("Saved media file to {Path} with relative url {Url} ({Bytes} bytes)", destinationPath, relativeUrl, finalBytes.Length);

        return new FileUploadResult(
            Url: relativeUrl,
            FileName: safeFileName,
            ContentType: finalContentType,
            Size: finalBytes.Length,
            Folder: sanitizedFolder);
    }

    public Task<bool> DeleteAsync(string? relativeOrPublicUrl, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(relativeOrPublicUrl))
        {
            return Task.FromResult(false);
        }

        const string uploadsPrefix = "/uploads/";
        var normalized = relativeOrPublicUrl.Replace('\\', '/');

        // Extract relative part if a full URL was provided
        var prefixIndex = normalized.IndexOf(uploadsPrefix, StringComparison.OrdinalIgnoreCase);
        if (prefixIndex < 0)
        {
            logger.LogWarning("Refusing to delete media file outside uploads directory: {Url}", relativeOrPublicUrl);
            return Task.FromResult(false);
        }

        var relativePath = normalized[prefixIndex..].TrimStart('/');

        var webRoot = hostEnvironment.WebRootPath;
        if (string.IsNullOrWhiteSpace(webRoot))
        {
            webRoot = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
        }

        var uploadsRoot = Path.GetFullPath(Path.Combine(webRoot, "uploads"));
        var uploadsRootWithSeparator = uploadsRoot.EndsWith(Path.DirectorySeparatorChar)
            ? uploadsRoot
            : uploadsRoot + Path.DirectorySeparatorChar;
        var targetFilePath = Path.GetFullPath(Path.Combine(webRoot, relativePath));

        // Security check: Guard against Directory Traversal (e.g. /uploads/../../secret.txt)
        if (!targetFilePath.StartsWith(uploadsRootWithSeparator, StringComparison.OrdinalIgnoreCase))
        {
            logger.LogWarning("Potential path traversal attempt detected when deleting: {Path}", targetFilePath);
            return Task.FromResult(false);
        }

        try
        {
            if (File.Exists(targetFilePath))
            {
                File.Delete(targetFilePath);
                logger.LogInformation("Successfully deleted media file: {Path}", targetFilePath);
                return Task.FromResult(true);
            }

            return Task.FromResult(false);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to delete media file at {Path}", targetFilePath);
            return Task.FromResult(false);
        }
    }

    private static bool TryOptimizeImageToWebp(byte[] sourceBytes, out byte[] webpBytes, out bool wasResized)
    {
        webpBytes = [];
        wasResized = false;

        try
        {
            using var skData = SKData.CreateCopy(sourceBytes);
            using var codec = SKCodec.Create(skData);
            if (codec is null)
            {
                return false;
            }

            var origin = codec.EncodedOrigin;
            using var decoded = SKBitmap.Decode(codec);
            if (decoded is null || decoded.Width <= 0 || decoded.Height <= 0)
            {
                return false;
            }

            using var oriented = ApplyExifOrientation(decoded, origin);
            var workingBitmap = oriented;
            SKBitmap? resizedBitmap = null;

            try
            {
                var maxSide = Math.Max(workingBitmap.Width, workingBitmap.Height);
                if (maxSide > MaxImageDimension)
                {
                    var scale = (double)MaxImageDimension / maxSide;
                    var targetWidth = Math.Max(1, (int)Math.Round(workingBitmap.Width * scale));
                    var targetHeight = Math.Max(1, (int)Math.Round(workingBitmap.Height * scale));

                    resizedBitmap = workingBitmap.Resize(
                        new SKImageInfo(targetWidth, targetHeight),
                        SKFilterQuality.High);

                    if (resizedBitmap is not null)
                    {
                        workingBitmap = resizedBitmap;
                        wasResized = true;
                    }
                }

                using var image = SKImage.FromBitmap(workingBitmap);
                using var encoded = image.Encode(SKEncodedImageFormat.Webp, WebpQuality);
                if (encoded is null)
                {
                    return false;
                }

                webpBytes = encoded.ToArray();
                return webpBytes.Length > 0;
            }
            finally
            {
                resizedBitmap?.Dispose();
            }
        }
        catch
        {
            return false;
        }
    }

    private static SKBitmap ApplyExifOrientation(SKBitmap bitmap, SKEncodedOrigin origin)
    {
        if (origin is SKEncodedOrigin.TopLeft or SKEncodedOrigin.Default)
        {
            return bitmap.Copy();
        }

        var swapDimensions = origin is
            SKEncodedOrigin.LeftTop or
            SKEncodedOrigin.RightTop or
            SKEncodedOrigin.RightBottom or
            SKEncodedOrigin.LeftBottom;

        var width = swapDimensions ? bitmap.Height : bitmap.Width;
        var height = swapDimensions ? bitmap.Width : bitmap.Height;

        var rotated = new SKBitmap(width, height, bitmap.ColorType, bitmap.AlphaType);
        using var canvas = new SKCanvas(rotated);

        switch (origin)
        {
            case SKEncodedOrigin.TopRight:
                canvas.Scale(-1, 1, width / 2f, 0);
                break;
            case SKEncodedOrigin.BottomRight:
                canvas.RotateDegrees(180, width / 2f, height / 2f);
                break;
            case SKEncodedOrigin.BottomLeft:
                canvas.Scale(1, -1, 0, height / 2f);
                break;
            case SKEncodedOrigin.LeftTop:
                canvas.Translate(width, 0);
                canvas.RotateDegrees(90);
                canvas.Scale(1, -1, 0, width / 2f);
                break;
            case SKEncodedOrigin.RightTop:
                canvas.Translate(width, 0);
                canvas.RotateDegrees(90);
                break;
            case SKEncodedOrigin.RightBottom:
                canvas.Translate(0, height);
                canvas.RotateDegrees(270);
                canvas.Scale(1, -1, 0, width / 2f);
                break;
            case SKEncodedOrigin.LeftBottom:
                canvas.Translate(0, height);
                canvas.RotateDegrees(270);
                break;
        }

        canvas.DrawBitmap(bitmap, 0, 0);
        canvas.Flush();
        return rotated;
    }

    private static string SanitizeFolder(string? folder)
    {
        if (string.IsNullOrWhiteSpace(folder))
        {
            return "general";
        }

        var trimmed = folder.Trim().ToLowerInvariant();
        return SafeFolderRegex().IsMatch(trimmed) ? trimmed : "general";
    }

    private static void ValidateFileSignature(Stream stream, string extension)
    {
        if (!stream.CanSeek)
        {
            return;
        }

        var header = new byte[12];
        var bytesRead = stream.Read(header, 0, header.Length);
        stream.Position = 0;

        if (bytesRead < 4)
        {
            throw new InvalidOperationException("File is empty or corrupted.");
        }

        var isValid = extension switch
        {
            ".jpg" or ".jpeg" => header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".png" => bytesRead >= 8 && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47 &&
                                        header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A,
            ".pdf" => header[0] == 0x25 && header[1] == 0x50 && header[2] == 0x44 && header[3] == 0x46,
            ".webp" => bytesRead >= 12 && header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46 &&
                                          header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50,
            _ => false
        };

        if (!isValid)
        {
            throw new InvalidOperationException($"File signature does not match the expected extension '{extension}'.");
        }
    }
}
