using System.Security.Cryptography;
using Xunit;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;
using System.Text;
using System.Xml;
using ICSharpCode.SharpZipLib.Zip;
using SevaSetu.Application.Common;
using SevaSetu.Application.Services;

namespace SevaSetu.Application.Tests;

public class OfflineKycVerifierTests
{
    [Fact]
    public void Loose_xml_is_rejected()
    {
        var error = Assert.Throws<AppException>(() => OfflineKycVerifier.Read("<OfflinePaperlessKyc referenceId=\"1234\"/>"u8.ToArray(), null));
        Assert.Contains("zip", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Published_uidai_certificate_is_the_one_we_ship()
    {
        var error = Assert.Throws<AppException>(() => OfflineKycVerifier.Read(Zip("<OfflinePaperlessKyc referenceId=\"1234\"/>", "ab12"), "ab12"));
        Assert.Contains("signature", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Signed_xml_keeps_last_4_and_name()
    {
        using var cert = TestCert();
        var xml = Sign(Sample("123420261214120000123", "Anita Sharma"), cert);

        var result = OfflineKycVerifier.Read(Zip(xml, "ab12"), "ab12", [cert]);

        Assert.Equal("1234", result.Last4);
        Assert.Equal("123420261214120000123", result.ReferenceId);
        Assert.Equal("Anita Sharma", result.Name);
        Assert.Equal(4, result.Last4.Length);
    }

    [Fact]
    public void Tampered_xml_is_rejected()
    {
        using var cert = TestCert();
        var xml = Sign(Sample("123420261214120000123", "Anita Sharma"), cert)
            .Replace("Anita Sharma", "Other Person", StringComparison.Ordinal);

        var error = Assert.Throws<AppException>(() => OfflineKycVerifier.Read(Zip(xml, "ab12"), "ab12", [cert]));
        Assert.Contains("changed", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Signature_from_another_certificate_is_rejected()
    {
        using var signer = TestCert();
        using var other = TestCert();
        var xml = Sign(Sample("123420261214120000123", "Anita Sharma"), signer);

        Assert.Throws<AppException>(() => OfflineKycVerifier.Read(Zip(xml, "ab12"), "ab12", [other]));
    }

    [Fact]
    public void Password_zip_opens_with_share_code()
    {
        using var cert = TestCert();
        var xml = Sign(Sample("987620261214120000123", "Ravi Das"), cert);
        var zip = Zip(xml, "ab12");

        var result = OfflineKycVerifier.Read(zip, "ab12", [cert]);

        Assert.Equal("9876", result.Last4);
        Assert.Equal("Ravi Das", result.Name);
    }

    [Fact]
    public void Wrong_share_code_is_rejected()
    {
        using var cert = TestCert();
        var zip = Zip(Sign(Sample("987620261214120000123", "Ravi Das"), cert), "ab12");

        Assert.Throws<AppException>(() => OfflineKycVerifier.Read(zip, "zz99", [cert]));
    }

    static string Sample(string referenceId, string name) =>
        $"""
        <OfflinePaperlessKyc referenceId="{referenceId}">
          <UidData>
            <Poi dob="01-01-1990" gender="F" name="{name}"/>
            <Poa country="India"/>
            <Pht></Pht>
          </UidData>
        </OfflinePaperlessKyc>
        """;

    static string Sign(string xml, X509Certificate2 cert)
    {
        var doc = new XmlDocument { PreserveWhitespace = true };
        doc.LoadXml(xml);
        var signed = new SignedXml(doc) { SigningKey = cert.GetRSAPrivateKey() };
        var reference = new Reference("");
        reference.AddTransform(new XmlDsigEnvelopedSignatureTransform());
        signed.AddReference(reference);
        var info = new KeyInfo();
        info.AddClause(new KeyInfoX509Data(cert));
        signed.KeyInfo = info;
        signed.ComputeSignature();
        doc.DocumentElement!.AppendChild(doc.ImportNode(signed.GetXml(), true));
        return doc.OuterXml;
    }

    static byte[] Zip(string xml, string password)
    {
        using var output = new MemoryStream();
        using (var zip = new ZipOutputStream(output) { IsStreamOwner = false, Password = password })
        {
            zip.SetLevel(9);
            var entry = new ZipEntry("offlineaadhaar.xml") { DateTime = DateTime.UtcNow };
            zip.PutNextEntry(entry);
            var bytes = Encoding.UTF8.GetBytes(xml);
            zip.Write(bytes, 0, bytes.Length);
            zip.CloseEntry();
        }
        return output.ToArray();
    }

    static X509Certificate2 TestCert()
    {
        using var rsa = RSA.Create(2048);
        var request = new CertificateRequest("CN=Test Offline KYC", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var cert = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(2));
        return X509CertificateLoader.LoadPkcs12(cert.Export(X509ContentType.Pfx), null, X509KeyStorageFlags.Exportable);
    }
}
