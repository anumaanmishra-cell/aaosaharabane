using SevaSetu.Domain;

namespace SevaSetu.Application.Services;

public interface IIdentityCheck
{
    AadhaarSource Source { get; }
    OfflineKycResult Read(byte[] payload, string? shareCode);
}

public sealed class OfflineXmlIdentityCheck : IIdentityCheck
{
    public AadhaarSource Source => AadhaarSource.OfflineXml;

    public OfflineKycResult Read(byte[] payload, string? shareCode) =>
        OfflineKycVerifier.Read(payload, shareCode);
}
