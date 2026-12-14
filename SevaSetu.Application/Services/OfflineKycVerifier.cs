using System.IO;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;
using System.Text;
using System.Xml;
using ICSharpCode.SharpZipLib.Zip;
using SevaSetu.Application.Common;

namespace SevaSetu.Application.Services;

public sealed record OfflineKycResult(string Last4, string ReferenceId, string Name);

public static class OfflineKycVerifier
{
    const string ExpectedSha256 = "E0304B9E61EE3640ECDDAE2DB4B617F2E2678F57DBC2826C2F86AC5C04F277DF";
    const int MaxBytes = 1_000_000;

    static readonly Lazy<X509Certificate2[]> Trusted = new(LoadUidaiCerts);

    public static OfflineKycResult Read(byte[] payload, string? shareCode) =>
        Read(payload, shareCode, Trusted.Value);

    public static OfflineKycResult Read(byte[] payload, string? shareCode, IReadOnlyCollection<X509Certificate2> trustedCerts)
    {
        if (payload.Length == 0 || payload.Length > MaxBytes)
            throw new AppException("Choose a UIDAI offline eKYC zip under 1 MB.");
        if (!IsZip(payload))
            throw new AppException("Upload the password-protected UIDAI offline eKYC zip. A loose XML file is not accepted.");
        if (trustedCerts.Count == 0)
            throw new AppException("UIDAI offline certificate is not configured.");
        return Parse(Unzip(payload, shareCode), trustedCerts);
    }

    static bool IsZip(byte[] payload) => payload.Length >= 2 && payload[0] == 0x50 && payload[1] == 0x4B;

    static string Unzip(byte[] payload, string? shareCode)
    {
        var code = (shareCode ?? "").Trim();
        if (code.Length != 4 || code.Any(c => !char.IsLetterOrDigit(c)))
            throw new AppException("Enter the 4-character share code you set on myAadhaar.");
        try
        {
            using var input = new MemoryStream(payload, writable: false);
            using var zip = new ZipFile(input) { IsStreamOwner = false, Password = code };
            foreach (ZipEntry entry in zip)
            {
                if (!entry.IsFile) continue;
                using var entryStream = zip.GetInputStream(entry);
                using var copy = new MemoryStream();
                var buffer = new byte[8192];
                long total = 0;
                int read;
                while ((read = entryStream.Read(buffer, 0, buffer.Length)) > 0)
                {
                    total += read;
                    if (total > MaxBytes) throw new AppException("Offline eKYC file is too large.");
                    copy.Write(buffer, 0, read);
                }
                var text = Encoding.UTF8.GetString(copy.ToArray());
                if (text.Contains("OfflinePaperlessKyc", StringComparison.Ordinal))
                    return text;
            }
        }
        catch (AppException)
        {
            throw;
        }
        catch (Exception ex) when (ex is ZipException or CryptographicException or InvalidDataException or FormatException)
        {
            throw new AppException("The share code did not open this offline eKYC file.");
        }
        throw new AppException("The share code did not open a UIDAI offline eKYC file.");
    }

    static OfflineKycResult Parse(string xml, IReadOnlyCollection<X509Certificate2> trustedCerts)
    {
        if (!xml.Contains("OfflinePaperlessKyc", StringComparison.Ordinal))
            throw new AppException("This file is not a UIDAI offline eKYC XML.");
        var doc = new XmlDocument { PreserveWhitespace = true };
        var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
        using (var reader = XmlReader.Create(new StringReader(xml), settings))
            doc.Load(reader);
        var root = doc.DocumentElement ?? throw new AppException("This file is not a UIDAI offline eKYC XML.");
        if (!root.LocalName.Equals("OfflinePaperlessKyc", StringComparison.Ordinal))
            throw new AppException("This file is not a UIDAI offline eKYC XML.");

        var signatures = root.GetElementsByTagName("Signature", SignedXml.XmlDsigNamespaceUrl);
        if (signatures.Count != 1 || signatures[0] is not XmlElement signature)
            throw new AppException("This offline eKYC file has no UIDAI signature.");
        var signed = new SignedXml(doc);
        signed.LoadXml(signature);
        if (!trustedCerts.Any(cert => signed.CheckSignature(cert, true)))
            throw new AppException("UIDAI did not sign this file, or the file was changed.");

        var referenceId = root.GetAttribute("referenceId").Trim();
        if (referenceId.Length is < 18 or > 32 || !referenceId.All(char.IsDigit))
            throw new AppException("This offline eKYC file has no usable reference id.");
        var last4 = referenceId[..4];
        var poi = root.GetElementsByTagName("Poi");
        var name = poi.Count == 0 ? "" : poi[0]?.Attributes?["name"]?.Value?.Trim() ?? "";
        if (name.Length is < 2 or > 120)
            throw new AppException("This offline eKYC file has no name.");
        return new OfflineKycResult(last4, referenceId, name);
    }

    static X509Certificate2[] LoadUidaiCerts()
    {
        var asm = typeof(OfflineKycVerifier).Assembly;
        using var stream = asm.GetManifestResourceStream("SevaSetu.Application.Certs.uidai_offline_publickey_2026.cer")
            ?? throw new InvalidOperationException("UIDAI offline certificate is missing from the build.");
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        var cert = X509CertificateLoader.LoadCertificate(copy.ToArray());
        var hash = cert.GetCertHashString(HashAlgorithmName.SHA256);
        if (!hash.Equals(ExpectedSha256, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("UIDAI offline certificate does not match the published fingerprint.");
        return [cert];
    }
}
