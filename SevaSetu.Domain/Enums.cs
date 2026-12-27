namespace SevaSetu.Domain;

public static class AppRoles
{
    public const string Family = "Family";
    public const string Caregiver = "Caregiver";
    public const string AgencyAdmin = "AgencyAdmin";
    public const string HospitalCoordinator = "HospitalCoordinator";
    public const string PlatformAdmin = "PlatformAdmin";
    public const string PlatformVerifier = "PlatformVerifier";
    public const string PlatformSupport = "PlatformSupport";
    public const string Elder = "Elder";
    public const string AdminDesk = PlatformAdmin + "," + PlatformVerifier + "," + PlatformSupport;
    public const string KycDesk = PlatformAdmin + "," + PlatformVerifier;
    public const string SupportDesk = PlatformAdmin + "," + PlatformSupport;
}

public enum KycStatus { Pending = 0, Passed = 1, Failed = 2 }
public enum CaregiverKind { Nurse = 0, Attendant = 1, Ayah = 2, Physio = 3 }
public enum IdentityKind { Aadhaar = 0, Passport = 1, Voter = 2, Dl = 3 }
public enum AadhaarSource { None = 0, OfflineXml = 1, DigiLocker = 2, PaidEkyc = 3 }

public static class CareKinds
{
    public static bool IsClinical(CaregiverKind kind) => kind is CaregiverKind.Nurse or CaregiverKind.Physio;
    public static bool IsNursing(CaregiverKind kind) => kind == CaregiverKind.Nurse;
    public static bool IsSupport(CaregiverKind kind) => kind is CaregiverKind.Attendant or CaregiverKind.Ayah;
}

public static class ReviewerSubjects
{
    public const string Caregiver = "caregiver";
    public const string Agency = "agency";
    public const string Hospital = "hospital";
}

public static class ReviewerCheckKinds
{
    public const string Identity = "identity";
    public const string Pan = "pan";
    public const string Nursing = "nursing";
    public const string PhysioCouncil = "physioCouncil";
    public const string Gstin = "gstin";
    public const string Cin = "cin";
    public const string ClinicalLicence = "clinicalLicence";
    public const string Police = "police";
}
public enum CareMode { Hourly = 0, TwelveHour = 1, LiveIn = 2 }
public enum RequestStatus { Open = 0, Accepted = 1, Declined = 2, Cancelled = 3, Booked = 4 }
public enum VisitStatus { Scheduled = 0, CheckedIn = 1, CheckedOut = 2, NoShow = 3, Cancelled = 4 }
public enum PaymentStatus { Unpaid = 0, Paid = 1 }
public enum PaymentMode { Cash = 0, Upi = 1 }
public enum MarStatus { Given = 0, Refused = 1, Held = 2 }
public enum IncidentKind { Fall = 0, Hospitalisation = 1, Other = 2 }
public enum ShiftStatus { Planned = 0, Replaced = 1, Cancelled = 2 }
