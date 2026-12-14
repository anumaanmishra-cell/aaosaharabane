using SevaSetu.Application.Common;
using SevaSetu.Application.Services;
using SevaSetu.Domain;
using Xunit;

namespace SevaSetu.Application.Tests;

public class KycPassTests
{
    [Fact]
    public void Pass_is_blocked_until_aadhaar_is_verified()
    {
        var cg = Caregiver();
        cg.Aadhaar = AadhaarCheck.FromLast4("1234");

        var error = Assert.Throws<AppException>(() => KycService.AssertPassCaregiver(cg));

        Assert.Contains("offline eKYC", error.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Nurse_pass_requires_council_name_number_expiry_and_certificate()
    {
        var cg = Caregiver();
        cg.Kind = CaregiverKind.Nurse;
        cg.Aadhaar.Stamp("1234", "123420261214120000123", "Anita Sharma", DateTime.UtcNow, AadhaarSource.OfflineXml);

        var blocked = Assert.Throws<AppException>(() => KycService.AssertPassCaregiver(cg));
        Assert.Contains("nursing council", blocked.Message, StringComparison.OrdinalIgnoreCase);

        cg.CouncilName = "Delhi Nursing Council";
        cg.CouncilNumber = "RN12345";
        cg.CouncilExpiry = DateTime.UtcNow.Date.AddDays(30);
        var still = Assert.Throws<AppException>(() => KycService.AssertPassCaregiver(cg));
        Assert.Contains("certificate", still.Message, StringComparison.OrdinalIgnoreCase);

        cg.Documents.Add(new KycDocument { Kind = "Certificate" });
        var qualification = Assert.Throws<AppException>(() => KycService.AssertPassCaregiver(cg));
        Assert.Contains("qualification", qualification.Message, StringComparison.OrdinalIgnoreCase);

        cg.Education.Add(new CaregiverEducation { Qualification = "GNM", Institute = "Delhi", YearCompleted = 2018, DocumentId = 1, DetailsMatch = true });
        KycService.AssertPassCaregiver(cg);
    }

    [Fact]
    public void Ayah_pass_requires_confirmed_training_or_work()
    {
        var cg = Caregiver();
        cg.Kind = CaregiverKind.Ayah;
        cg.IdKind = IdentityKind.Passport;
        cg.AltIdNumber = "Z1234567";

        var blocked = Assert.Throws<AppException>(() => KycService.AssertPassCaregiver(cg));
        Assert.Contains("work record", blocked.Message, StringComparison.OrdinalIgnoreCase);

        cg.Experience.Add(new CaregiverExperience { Employer = "Sharma household", RoleTitle = "Ayah", StartedOn = DateTime.UtcNow.Date.AddYears(-2), DocumentId = 2, DetailsMatch = true });
        KycService.AssertPassCaregiver(cg);
    }

    [Fact]
    public void Other_id_kinds_do_not_require_offline_aadhaar()
    {
        var cg = Caregiver();
        cg.IdKind = IdentityKind.Passport;
        cg.AltIdNumber = "Z1234567";
        cg.Experience.Add(new CaregiverExperience { Employer = "Home", RoleTitle = "Attendant", StartedOn = DateTime.UtcNow.Date.AddYears(-1), DocumentId = 3, DetailsMatch = true });

        KycService.AssertPassCaregiver(cg);
    }

    [Fact]
    public void Org_pass_requires_a_confirmed_gst_certificate()
    {
        var docs = new List<OrgDocument> { new() { Kind = "Gst" } };
        var blocked = Assert.Throws<AppException>(() => KycService.AssertPassOrg(false, null, docs));
        Assert.Contains("GST", blocked.Message, StringComparison.OrdinalIgnoreCase);

        docs[0].DetailsMatch = true;
        KycService.AssertPassOrg(false, null, docs);
    }

    static CaregiverProfile Caregiver() => new()
    {
        Kind = CaregiverKind.Attendant,
        IdKind = IdentityKind.Aadhaar,
        Aadhaar = new AadhaarCheck(),
        Documents = new List<KycDocument>()
    };
}
