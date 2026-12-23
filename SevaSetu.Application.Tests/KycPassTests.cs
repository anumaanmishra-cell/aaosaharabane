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
        var fresher = Assert.Throws<AppException>(() => KycService.AssertPassCaregiver(cg));
        Assert.Contains("fresher", fresher.Message, StringComparison.OrdinalIgnoreCase);

        cg.IsFresher = false;
        var work = Assert.Throws<AppException>(() => KycService.AssertPassCaregiver(cg));
        Assert.Contains("work record", work.Message, StringComparison.OrdinalIgnoreCase);

        cg.IsFresher = true;
        KycService.AssertPassCaregiver(cg);
    }

    [Fact]
    public void Staff_pack_names_the_parent_organisation()
    {
        var cg = Caregiver();
        cg.User = new ApplicationUser { FullName = "Asha" };
        cg.Education = [];
        cg.Experience = [];
        cg.AgencyId = 4;
        cg.Agency = new Agency { Id = 4, Name = "Care Home" };

        var pack = KycService.MapKycPack(cg, []);

        Assert.Equal("agency", pack.OrgKind);
        Assert.Equal(4, pack.OrgId);
        Assert.Equal("Care Home", pack.OrgName);
    }

    [Fact]
    public void A_staff_bill_keeps_the_organisation_cut_and_the_platform_fee()
    {
        var split = BillingService.SplitBill(1000, 20);

        Assert.Equal(200, split.OrgCutAmount);
        Assert.Equal(800, split.StaffShare);
        Assert.Equal(100, split.PlatformFee);
        Assert.Throws<AppException>(() => BillingService.RequireCut(5));
    }

    [Fact]
    public void An_independent_bill_has_no_organisation_cut()
    {
        var split = BillingService.SplitBill(1000, 0);

        Assert.Equal(0, split.OrgCutAmount);
        Assert.Equal(1000, split.StaffShare);
        Assert.Equal(100, split.PlatformFee);
    }

    [Fact]
    public void A_second_identity_file_replaces_the_previous_one_and_qualifications_do_not()
    {
        Assert.True(KycService.ReplacesPreviousFile("Pan"));
        Assert.True(KycService.ReplacesPreviousFile("Certificate"));
        Assert.False(KycService.ReplacesPreviousFile("Education"));
        Assert.False(KycService.ReplacesPreviousFile("Experience"));
    }

    [Fact]
    public void Ayah_pass_requires_confirmed_training_or_work()
    {
        var cg = Caregiver();
        cg.Kind = CaregiverKind.Ayah;
        cg.IdKind = IdentityKind.Passport;
        cg.AltIdNumber = "Z1234567";

        var blocked = Assert.Throws<AppException>(() => KycService.AssertPassCaregiver(cg));
        Assert.Contains("training", blocked.Message, StringComparison.OrdinalIgnoreCase);

        cg.Education.Add(new CaregiverEducation { Qualification = "Home care training", Institute = "Local centre", YearCompleted = 2020, DocumentId = 4, DetailsMatch = true });
        cg.IsFresher = true;
        KycService.AssertPassCaregiver(cg);
    }

    [Fact]
    public void Other_id_kinds_do_not_require_offline_aadhaar()
    {
        var cg = Caregiver();
        cg.IdKind = IdentityKind.Passport;
        cg.AltIdNumber = "Z1234567";
        cg.Education.Add(new CaregiverEducation { Qualification = "Home care training", Institute = "Local centre", YearCompleted = 2020, DocumentId = 3, DetailsMatch = true });
        cg.IsFresher = true;

        KycService.AssertPassCaregiver(cg);
    }

    [Fact]
    public void Org_submit_is_blocked_until_the_pan_document_is_confirmed()
    {
        var check = CompleteOrg() with
        {
            Documents = [new OrgDocument { Id = 1, Kind = "Gst", DetailsMatch = true }, new OrgDocument { Id = 2, Kind = "Shop", DetailsMatch = true }]
        };
        var blocked = Assert.Throws<AppException>(() => KycService.AssertSubmitOrg(check));
        Assert.Contains("PAN", blocked.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Org_submit_succeeds_when_required_confirms_exist()
    {
        KycService.AssertSubmitOrg(CompleteOrg());
    }

    [Fact]
    public void Org_pass_is_blocked_until_the_application_is_submitted()
    {
        var check = CompleteOrg() with { SubmittedAt = null };
        var blocked = Assert.Throws<AppException>(() => KycService.AssertPassOrg(check));
        Assert.Contains("submits", blocked.Message, StringComparison.OrdinalIgnoreCase);

        KycService.AssertPassOrg(check with { SubmittedAt = DateTime.UtcNow });
    }

    static OrgKycCheck CompleteOrg() => new(
        "City Hospital", "City Hospital Pvt Ltd", "Proprietorship", "AABCU9603R", "07AABCU9603R1ZM", null, "110001", "12 Green Park",
        "Dr. Coordinator", "Medical superintendent", "9811100006", "hospital@city.example",
        false, null, null, null, DateTime.UtcNow,
        [
            new OrgDocument { Id = 1, Kind = "Gst", DetailsMatch = true },
            new OrgDocument { Id = 2, Kind = "Pan", DetailsMatch = true },
            new OrgDocument { Id = 3, Kind = "Shop", DetailsMatch = true }
        ],
        DateTime.UtcNow);

    static CaregiverProfile Caregiver() => new()
    {
        Kind = CaregiverKind.Attendant,
        IdKind = IdentityKind.Aadhaar,
        Aadhaar = new AadhaarCheck(),
        Documents = new List<KycDocument>()
    };
}
