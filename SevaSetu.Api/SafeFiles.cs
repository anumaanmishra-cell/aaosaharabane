using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace SevaSetu.Api;

public static class SafeFiles
{
    public static IActionResult Result(ControllerBase controller, Stream content, string type, string fileName, bool download)
    {
        var safeType = type is "image/jpeg" or "image/png" or "image/webp" or "application/pdf"
            ? type
            : "application/octet-stream";
        var safeName = Sanitize(fileName, safeType);
        controller.Response.Headers.ContentDisposition = new ContentDispositionHeaderValue(download ? "attachment" : "inline")
        {
            FileName = safeName,
            FileNameStar = safeName
        }.ToString();
        return controller.File(content, safeType);
    }

    public static string NameFor(string type, string stem) => type switch
    {
        "image/png" => $"{stem}.png",
        "image/webp" => $"{stem}.webp",
        "application/pdf" => $"{stem}.pdf",
        _ => $"{stem}.jpg"
    };

    static string Sanitize(string fileName, string type)
    {
        var raw = string.IsNullOrWhiteSpace(fileName) ? NameFor(type, "file") : fileName;
        var cleaned = string.Join("_", raw.Split(Path.GetInvalidFileNameChars(), StringSplitOptions.RemoveEmptyEntries)).Replace("\"", "");
        return string.IsNullOrWhiteSpace(cleaned) ? NameFor(type, "file") : cleaned;
    }
}
