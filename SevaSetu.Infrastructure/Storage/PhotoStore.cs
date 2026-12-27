using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using SevaSetu.Application.Common;

namespace SevaSetu.Infrastructure.Storage;

public class PhotoStore(IConfiguration config, IWebHostEnvironment env, IFileScanner scanner) : IPhotoStore
{
    public async Task<(string Key, string ContentType)> SaveAsync(Stream content, CancellationToken ct, bool allowPdf = false)
    {
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, ct);
        var bytes = buffer.ToArray();
        var contentType = Detect(bytes, allowPdf) ?? throw new AppException(allowPdf
            ? "Upload a JPEG, PNG, WebP, or PDF file."
            : "Upload a JPEG, PNG, or WebP image.");
        await scanner.ScanAsync(bytes, ct);
        var key = $"{Guid.NewGuid():N}{Extension(contentType)}";
        buffer.Position = 0;
        var conn = config["Blob:ConnectionString"];
        var containerName = config["Blob:Container"] ?? "sevasetu-photos";
        if (!string.IsNullOrWhiteSpace(conn))
        {
            var container = new BlobContainerClient(conn, containerName);
            await container.CreateIfNotExistsAsync(PublicAccessType.None, cancellationToken: ct);
            var blob = container.GetBlobClient(key);
            await blob.UploadAsync(buffer, new BlobHttpHeaders { ContentType = contentType }, cancellationToken: ct);
            return (key, contentType);
        }
        var dir = Path.Combine(env.ContentRootPath, "App_Data", "photos");
        Directory.CreateDirectory(dir);
        await using var file = File.Create(Path.Combine(dir, key));
        await buffer.CopyToAsync(file, ct);
        return (key, contentType);
    }

    public async Task<(Stream Content, string ContentType)?> OpenAsync(string key, CancellationToken ct)
    {
        if (key.Contains("..") || key.Contains('/') || key.Contains('\\'))
            return null;
        var conn = config["Blob:ConnectionString"];
        var containerName = config["Blob:Container"] ?? "sevasetu-photos";
        if (!string.IsNullOrWhiteSpace(conn))
        {
            var blob = new BlobContainerClient(conn, containerName).GetBlobClient(key);
            if (!await blob.ExistsAsync(ct)) return null;
            var download = await blob.DownloadStreamingAsync(cancellationToken: ct);
            return (download.Value.Content, download.Value.Details.ContentType ?? GuessType(key));
        }
        var path = Path.Combine(env.ContentRootPath, "App_Data", "photos", key);
        if (!File.Exists(path)) return null;
        return (File.OpenRead(path), GuessType(key));
    }

    public async Task DeleteAsync(string key, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(key) || key.Contains("..") || key.Contains('/') || key.Contains('\\'))
            return;
        var conn = config["Blob:ConnectionString"];
        var containerName = config["Blob:Container"] ?? "sevasetu-photos";
        if (!string.IsNullOrWhiteSpace(conn))
        {
            var blob = new BlobContainerClient(conn, containerName).GetBlobClient(key);
            await blob.DeleteIfExistsAsync(cancellationToken: ct);
            return;
        }
        var path = Path.Combine(env.ContentRootPath, "App_Data", "photos", key);
        if (File.Exists(path)) File.Delete(path);
    }

    static string? Detect(ReadOnlySpan<byte> bytes, bool allowPdf)
    {
        if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
            return "image/jpeg";
        if (bytes.Length >= 8 && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47)
            return "image/png";
        if (bytes.Length >= 12
            && bytes[0] == 0x52 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x46
            && bytes[8] == 0x57 && bytes[9] == 0x45 && bytes[10] == 0x42 && bytes[11] == 0x50)
            return "image/webp";
        if (allowPdf && bytes.Length >= 4 && bytes[0] == 0x25 && bytes[1] == 0x50 && bytes[2] == 0x44 && bytes[3] == 0x46)
            return "application/pdf";
        return null;
    }

    private static string Extension(string contentType) => contentType switch
    {
        "image/png" => ".png",
        "image/webp" => ".webp",
        "application/pdf" => ".pdf",
        _ => ".jpg"
    };

    private static string GuessType(string key) => Path.GetExtension(key).ToLowerInvariant() switch
    {
        ".png" => "image/png",
        ".webp" => "image/webp",
        ".pdf" => "application/pdf",
        _ => "image/jpeg"
    };
}
