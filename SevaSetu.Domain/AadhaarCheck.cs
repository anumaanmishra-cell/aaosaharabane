namespace SevaSetu.Domain;

public interface IHasAadhaar
{
    AadhaarCheck Aadhaar { get; set; }
}

public class AadhaarCheck
{
    public string? Last4 { get; set; }
    public string? ReferenceId { get; set; }
    public string? VerifiedName { get; set; }
    public DateTime? VerifiedAt { get; set; }
    public AadhaarSource Source { get; set; } = AadhaarSource.None;

    public void Stamp(string last4, string referenceId, string name, DateTime verifiedAt, AadhaarSource source)
    {
        Last4 = last4;
        ReferenceId = referenceId;
        VerifiedName = name;
        VerifiedAt = verifiedAt;
        Source = source;
    }

    public void Clear()
    {
        Last4 = null;
        ReferenceId = null;
        VerifiedName = null;
        VerifiedAt = null;
        Source = AadhaarSource.None;
    }

    public static AadhaarCheck FromLast4(string? last4) => new() { Last4 = last4 };
}
