using System.Net.Http.Headers;
using System.Text;
using Microsoft.Extensions.Configuration;
using SevaSetu.Application.Common;

namespace SevaSetu.Infrastructure.Storage;

public class FileScanner(IConfiguration config, IHttpClientFactory http) : IFileScanner
{
    static readonly byte[] Eicar = Encoding.ASCII.GetBytes("X5O!P%@AP[4\\PZX54(P^)7CC)7}$EICAR-STANDARD-ANTIVIRUS-TEST-FILE!$H+H*");

    public async Task ScanAsync(byte[] content, CancellationToken ct)
    {
        if (Contains(content, Eicar))
            throw new AppException("This file failed the malware check.");
        var url = config["FileScan:Url"];
        if (string.IsNullOrWhiteSpace(url))
            return;
        using var body = new ByteArrayContent(content);
        body.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        using var res = await http.CreateClient().PostAsync(url, body, ct);
        if (!res.IsSuccessStatusCode)
            throw new AppException("This file failed the malware check.");
        var text = await res.Content.ReadAsStringAsync(ct);
        if (text.Contains("FOUND", StringComparison.OrdinalIgnoreCase) || text.Contains("infected", StringComparison.OrdinalIgnoreCase))
            throw new AppException("This file failed the malware check.");
    }

    static bool Contains(byte[] haystack, byte[] needle)
    {
        if (needle.Length == 0 || haystack.Length < needle.Length) return false;
        for (var i = 0; i <= haystack.Length - needle.Length; i++)
        {
            var match = true;
            for (var j = 0; j < needle.Length; j++)
            {
                if (haystack[i + j] != needle[j]) { match = false; break; }
            }
            if (match) return true;
        }
        return false;
    }
}
