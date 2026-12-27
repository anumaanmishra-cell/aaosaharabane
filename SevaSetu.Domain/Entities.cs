using Microsoft.AspNetCore.Identity;

namespace SevaSetu.Domain;

public interface IHasPostalAddress
{
    string City { get; set; }
    int? CountryId { get; set; }
    int? StateId { get; set; }
    int? DistrictId { get; set; }
    string? Pincode { get; set; }
    string? HouseNumber { get; set; }
    string? Line1 { get; set; }
    string? Line2 { get; set; }
    string? Nearby { get; set; }
    Country? Country { get; set; }
    State? State { get; set; }
    District? District { get; set; }
}

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public bool WhatsAppOptOut { get; set; } = true;
    public DateTime? AcceptedTermsAt { get; set; }
    public bool ConsentHealthRecords { get; set; }
    public DateTime? DeletionRequestedAt { get; set; }
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
}

public class RefreshToken
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public bool Revoked { get; set; }
    public ApplicationUser User { get; set; } = null!;
}

public class FamilyProfile : IHasPostalAddress
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string City { get; set; } = "Delhi NCR";
    public int? CountryId { get; set; }
    public int? StateId { get; set; }
    public int? DistrictId { get; set; }
    public string? Pincode { get; set; }
    public string? HouseNumber { get; set; }
    public string? Line1 { get; set; }
    public string? Line2 { get; set; }
    public string? Nearby { get; set; }
    public ApplicationUser User { get; set; } = null!;
    public Country? Country { get; set; }
    public State? State { get; set; }
    public District? District { get; set; }
    public ICollection<Elder> Elders { get; set; } = new List<Elder>();
}

public class Agency : IHasPostalAddress, IHasAadhaar
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string City { get; set; } = "Delhi NCR";
    public string? Gstin { get; set; }
    public string? LegalName { get; set; }
    public string? Address { get; set; }
    public string? Pan { get; set; }
    public AadhaarCheck Aadhaar { get; set; } = new();
    public string? ClinicalLicenceNo { get; set; }
    public string? ClinicalLicenceAuthority { get; set; }
    public DateTime? ClinicalLicenceExpiry { get; set; }
    public KycStatus KycStatus { get; set; } = KycStatus.Pending;
    public string? KycReason { get; set; }
    public string? Cin { get; set; }
    public bool ClaimsClinicalNursing { get; set; }
    public string? EntityType { get; set; }
    public string? AuthorisedPersonName { get; set; }
    public string? AuthorisedPersonDesignation { get; set; }
    public string? AuthorisedPersonMobile { get; set; }
    public string? AuthorisedPersonEmail { get; set; }
    public DateTime? ServicesSavedAt { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public ICollection<OrgDocument> Documents { get; set; } = new List<OrgDocument>();
    public int? CountryId { get; set; }
    public int? StateId { get; set; }
    public int? DistrictId { get; set; }
    public string? Pincode { get; set; }
    public string? HouseNumber { get; set; }
    public string? Line1 { get; set; }
    public string? Line2 { get; set; }
    public string? Nearby { get; set; }
    public Country? Country { get; set; }
    public State? State { get; set; }
    public District? District { get; set; }
    public string Sac { get; set; } = "9993";
    public decimal CgstPercent { get; set; }
    public decimal SgstPercent { get; set; }
    public decimal IgstPercent { get; set; }
    public bool GstEnabled { get; set; }
    public bool InterState { get; set; }
    public int? PlaceOfSupplyStateId { get; set; }
    public string InvoicePrefix { get; set; } = "SS";
    public decimal HourlyRate { get; set; } = 250m;
    public decimal LiveInDayRate { get; set; } = 1800m;
    public decimal StaffCutPercent { get; set; } = 20m;
    public string? ManpowerLicence { get; set; }
    public string? SlaNote { get; set; }
    public bool Suspended { get; set; }
    public string? UpiId { get; set; }
    public string? PayeeName { get; set; }
    public string? PaymentNote { get; set; }
    public string? PaymentQrKey { get; set; }
    public string? PaymentQrContentType { get; set; }
    public ICollection<Branch> Branches { get; set; } = new List<Branch>();
    public ICollection<CaregiverProfile> Staff { get; set; } = new List<CaregiverProfile>();
}

public class Branch
{
    public int Id { get; set; }
    public int AgencyId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public Agency Agency { get; set; } = null!;
}

public class CaregiverProfile : IHasPostalAddress, IHasAadhaar
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public int? AgencyId { get; set; }
    public int? HospitalOrgId { get; set; }
    public string Phone { get; set; } = string.Empty;
    public string City { get; set; } = "Delhi NCR";
    public CaregiverKind Kind { get; set; }
    public string Languages { get; set; } = "Hindi, English";
    public string? Gender { get; set; }
    public bool LiveInOk { get; set; } = true;
    public int Years { get; set; }
    public decimal HourlyRate { get; set; } = 300m;
    public decimal TwelveHourRate { get; set; } = 1800m;
    public decimal LiveInDayRate { get; set; } = 2000m;
    public string? UpiId { get; set; }
    public string? PayeeName { get; set; }
    public string? PaymentNote { get; set; }
    public string? PaymentQrKey { get; set; }
    public string? PaymentQrContentType { get; set; }
    public KycStatus KycStatus { get; set; } = KycStatus.Pending;
    public string? KycReason { get; set; }
    public bool BackgroundCheckFlag { get; set; }
    public string? Gstin { get; set; }
    public string? LegalName { get; set; }
    public string? Address { get; set; }
    public string? Pan { get; set; }
    public AadhaarCheck Aadhaar { get; set; } = new();
    public bool AadhaarConsent { get; set; }
    public IdentityKind IdKind { get; set; } = IdentityKind.Aadhaar;
    public string? AltIdNumber { get; set; }
    public string? CouncilName { get; set; }
    public string? CouncilNumber { get; set; }
    public DateTime? CouncilExpiry { get; set; }
    public DateTime? CouncilCompletedAt { get; set; }
    public bool? IsFresher { get; set; }
    public string? Nuid { get; set; }
    public int? CountryId { get; set; }
    public int? StateId { get; set; }
    public int? DistrictId { get; set; }
    public string? Pincode { get; set; }
    public string? HouseNumber { get; set; }
    public string? Line1 { get; set; }
    public string? Line2 { get; set; }
    public string? Nearby { get; set; }
    public Country? Country { get; set; }
    public State? State { get; set; }
    public District? District { get; set; }
    public string Sac { get; set; } = "9993";
    public decimal CgstPercent { get; set; }
    public decimal SgstPercent { get; set; }
    public decimal IgstPercent { get; set; }
    public bool GstEnabled { get; set; }
    public bool InterState { get; set; }
    public int? PlaceOfSupplyStateId { get; set; }
    public string InvoicePrefix { get; set; } = "SS";
    public ApplicationUser User { get; set; } = null!;
    public Agency? Agency { get; set; }
    public HospitalOrg? Hospital { get; set; }
    public ICollection<KycDocument> Documents { get; set; } = new List<KycDocument>();
    public ICollection<CaregiverEducation> Education { get; set; } = new List<CaregiverEducation>();
    public ICollection<CaregiverExperience> Experience { get; set; } = new List<CaregiverExperience>();
}

public class CaregiverEducation
{
    public int Id { get; set; }
    public int CaregiverId { get; set; }
    public string Qualification { get; set; } = string.Empty;
    public string Institute { get; set; } = string.Empty;
    public int YearCompleted { get; set; }
    public int? DocumentId { get; set; }
    public bool DetailsMatch { get; set; }
    public CaregiverProfile Caregiver { get; set; } = null!;
    public KycDocument? Document { get; set; }
}

public class CaregiverExperience
{
    public int Id { get; set; }
    public int CaregiverId { get; set; }
    public string Employer { get; set; } = string.Empty;
    public string RoleTitle { get; set; } = string.Empty;
    public DateTime StartedOn { get; set; }
    public DateTime? EndedOn { get; set; }
    public int? DocumentId { get; set; }
    public bool DetailsMatch { get; set; }
    public CaregiverProfile Caregiver { get; set; } = null!;
    public KycDocument? Document { get; set; }
}

public class KycDocument
{
    public int Id { get; set; }
    public int CaregiverId { get; set; }
    public string Kind { get; set; } = "Id";
    public string Label { get; set; } = string.Empty;
    public string? BlobKey { get; set; }
    public string? ContentType { get; set; }
    public DateTime? ExpiresOn { get; set; }
    public CaregiverProfile Caregiver { get; set; } = null!;
}

public class CarePhoto
{
    public int Id { get; set; }
    public int EpisodeId { get; set; }
    public string Kind { get; set; } = "Wound";
    public string BlobKey { get; set; } = string.Empty;
    public string ContentType { get; set; } = "image/jpeg";
    public DateTime At { get; set; } = DateTime.UtcNow;
    public CareEpisode Episode { get; set; } = null!;
}

public class HospitalOrg : IHasPostalAddress, IHasAadhaar
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string City { get; set; } = "Delhi NCR";
    public string? Gstin { get; set; }
    public string? LegalName { get; set; }
    public string? Pan { get; set; }
    public AadhaarCheck Aadhaar { get; set; } = new();
    public string? ClinicalLicenceNo { get; set; }
    public string? ClinicalLicenceAuthority { get; set; }
    public DateTime? ClinicalLicenceExpiry { get; set; }
    public KycStatus KycStatus { get; set; } = KycStatus.Pending;
    public string? KycReason { get; set; }
    public string? Cin { get; set; }
    public bool ClaimsClinicalNursing { get; set; }
    public string? EntityType { get; set; }
    public string? AuthorisedPersonName { get; set; }
    public string? AuthorisedPersonDesignation { get; set; }
    public string? AuthorisedPersonMobile { get; set; }
    public string? AuthorisedPersonEmail { get; set; }
    public DateTime? ServicesSavedAt { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public string? Address { get; set; }
    public string Sac { get; set; } = "9993";
    public decimal CgstPercent { get; set; }
    public decimal SgstPercent { get; set; }
    public decimal IgstPercent { get; set; }
    public bool GstEnabled { get; set; }
    public bool InterState { get; set; }
    public int? PlaceOfSupplyStateId { get; set; }
    public string InvoicePrefix { get; set; } = "SS";
    public decimal StaffCutPercent { get; set; } = 20m;
    public string? ManpowerLicence { get; set; }
    public string? SlaNote { get; set; }
    public bool Suspended { get; set; }
    public string? UpiId { get; set; }
    public string? PayeeName { get; set; }
    public string? PaymentNote { get; set; }
    public string? PaymentQrKey { get; set; }
    public string? PaymentQrContentType { get; set; }
    public ICollection<OrgDocument> Documents { get; set; } = new List<OrgDocument>();
    public int? CountryId { get; set; }
    public int? StateId { get; set; }
    public int? DistrictId { get; set; }
    public string? Pincode { get; set; }
    public string? HouseNumber { get; set; }
    public string? Line1 { get; set; }
    public string? Line2 { get; set; }
    public string? Nearby { get; set; }
    public Country? Country { get; set; }
    public State? State { get; set; }
    public District? District { get; set; }
}

public class OrgDocument
{
    public int Id { get; set; }
    public int? AgencyId { get; set; }
    public int? HospitalOrgId { get; set; }
    public string Kind { get; set; } = "Gst";
    public string Label { get; set; } = string.Empty;
    public string? BlobKey { get; set; }
    public string? ContentType { get; set; }
    public bool DetailsMatch { get; set; }
    public Agency? Agency { get; set; }
    public HospitalOrg? Hospital { get; set; }
}

public class HospitalElderShare
{
    public int Id { get; set; }
    public int HospitalOrgId { get; set; }
    public int ElderId { get; set; }
    public DateTime ConsentedAt { get; set; } = DateTime.UtcNow;
    public HospitalOrg Hospital { get; set; } = null!;
    public Elder Elder { get; set; } = null!;
}

public class DataAccessLog
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string? Detail { get; set; }
    public DateTime At { get; set; } = DateTime.UtcNow;
}

public class HospitalCoordinator
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public int HospitalOrgId { get; set; }
    public string Phone { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;
    public HospitalOrg Hospital { get; set; } = null!;
}

public class Elder : IHasPostalAddress, IHasAadhaar
{
    public int Id { get; set; }
    public int FamilyId { get; set; }
    public string? UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public int Age { get; set; }
    public string? Gender { get; set; }
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = "Delhi NCR";
    public AadhaarCheck Aadhaar { get; set; } = new();
    public int? CountryId { get; set; }
    public int? StateId { get; set; }
    public int? DistrictId { get; set; }
    public string? Pincode { get; set; }
    public string? HouseNumber { get; set; }
    public string? Line1 { get; set; }
    public string? Line2 { get; set; }
    public string? Nearby { get; set; }
    public Country? Country { get; set; }
    public State? State { get; set; }
    public District? District { get; set; }
    public string? Conditions { get; set; }
    public string? Allergies { get; set; }
    public string? EmergencyContact { get; set; }
    public bool ConsentHealth { get; set; }
    public bool ConsentPhotos { get; set; }
    public FamilyProfile Family { get; set; } = null!;
    public ICollection<CareEpisode> Episodes { get; set; } = new List<CareEpisode>();
    public ICollection<HospitalElderShare> HospitalShares { get; set; } = new List<HospitalElderShare>();
}

public class CareEpisode
{
    public int Id { get; set; }
    public int ElderId { get; set; }
    public int? AgencyId { get; set; }
    public int? HospitalOrgId { get; set; }
    public DateTime StartDate { get; set; }
    public string PlanTemplate { get; set; } = "general";
    public string? PlanNotes { get; set; }
    public bool Active { get; set; } = true;
    public Elder Elder { get; set; } = null!;
    public Agency? Agency { get; set; }
    public HospitalPacket? HospitalPacket { get; set; }
}

public class HospitalPacket
{
    public int Id { get; set; }
    public int EpisodeId { get; set; }
    public string Diagnosis { get; set; } = string.Empty;
    public string Meds { get; set; } = string.Empty;
    public DateTime? FollowUpOn { get; set; }
    public string? DoctorName { get; set; }
    public string? DoctorRegNo { get; set; }
    public string? RedFlagNotes { get; set; }
    public string? DischargeFileKey { get; set; }
    public string? DischargeContentType { get; set; }
    public CareEpisode Episode { get; set; } = null!;
}

public class CareRequest
{
    public int Id { get; set; }
    public int ElderId { get; set; }
    public int? CaregiverId { get; set; }
    public int? AgencyId { get; set; }
    public CareMode Mode { get; set; }
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public string? Notes { get; set; }
    public string? Preferences { get; set; }
    public RequestStatus Status { get; set; } = RequestStatus.Open;
    public bool InstantBook { get; set; }
    public Elder Elder { get; set; } = null!;
    public CaregiverProfile? Caregiver { get; set; }
    public Agency? Agency { get; set; }
}

public class Assignment
{
    public int Id { get; set; }
    public int EpisodeId { get; set; }
    public int CaregiverId { get; set; }
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public bool Active { get; set; } = true;
    public CareEpisode Episode { get; set; } = null!;
    public CaregiverProfile Caregiver { get; set; } = null!;
}

public class Shift
{
    public int Id { get; set; }
    public int EpisodeId { get; set; }
    public int CaregiverId { get; set; }
    public DateTime SlotStart { get; set; }
    public DateTime SlotEnd { get; set; }
    public ShiftStatus Status { get; set; } = ShiftStatus.Planned;
    public DateTime? ReminderSentAt { get; set; }
    public DateTime? ReplacementRequestedAt { get; set; }
    public DateTime? ReplacedAt { get; set; }
    public CareEpisode Episode { get; set; } = null!;
    public CaregiverProfile Caregiver { get; set; } = null!;
    public Visit? Visit { get; set; }
}

public class CalendarBlock
{
    public int Id { get; set; }
    public int CaregiverId { get; set; }
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public CaregiverProfile Caregiver { get; set; } = null!;
}

public class Visit
{
    public int Id { get; set; }
    public int ShiftId { get; set; }
    public VisitStatus Status { get; set; } = VisitStatus.Scheduled;
    public DateTime? CheckInAt { get; set; }
    public DateTime? CheckOutAt { get; set; }
    public string? Note { get; set; }
    public string? HandoverNote { get; set; }
    public Shift Shift { get; set; } = null!;
}

public class CareLog
{
    public int Id { get; set; }
    public int EpisodeId { get; set; }
    public DateTime LogDate { get; set; }
    public int ComfortScore { get; set; }
    public string? Meals { get; set; }
    public string? Mobility { get; set; }
    public string? Note { get; set; }
    public string? AuthorUserId { get; set; }
    public DateTime RecordedAt { get; set; } = DateTime.UtcNow;
    public CareEpisode Episode { get; set; } = null!;
}

public class AdlEntry
{
    public int Id { get; set; }
    public int EpisodeId { get; set; }
    public DateTime At { get; set; }
    public string Activity { get; set; } = string.Empty;
    public CareEpisode Episode { get; set; } = null!;
}

public class VitalLog
{
    public int Id { get; set; }
    public int EpisodeId { get; set; }
    public DateTime LogDate { get; set; }
    public decimal? Systolic { get; set; }
    public decimal? Diastolic { get; set; }
    public decimal? Pulse { get; set; }
    public decimal? TempC { get; set; }
    public decimal? Sugar { get; set; }
    public string? AuthorUserId { get; set; }
    public DateTime RecordedAt { get; set; } = DateTime.UtcNow;
    public CareEpisode Episode { get; set; } = null!;
}

public class MarLine
{
    public int Id { get; set; }
    public int EpisodeId { get; set; }
    public string Drug { get; set; } = string.Empty;
    public string Dose { get; set; } = string.Empty;
    public DateTime ScheduledAt { get; set; }
    public MarStatus Status { get; set; }
    public string? WitnessName { get; set; }
    public string? AuthorUserId { get; set; }
    public DateTime RecordedAt { get; set; } = DateTime.UtcNow;
    public bool TakenByElder { get; set; }
    public CareEpisode Episode { get; set; } = null!;
}

public class Incident
{
    public int Id { get; set; }
    public int EpisodeId { get; set; }
    public IncidentKind Kind { get; set; }
    public string Note { get; set; } = string.Empty;
    public DateTime At { get; set; } = DateTime.UtcNow;
    public bool FamilyNotified { get; set; }
    public string? AuthorUserId { get; set; }
    public CareEpisode Episode { get; set; } = null!;
}

public class SosEvent
{
    public int Id { get; set; }
    public int ElderId { get; set; }
    public bool Ok { get; set; }
    public DateTime At { get; set; } = DateTime.UtcNow;
    public Elder Elder { get; set; } = null!;
}

public class Invoice
{
    public int Id { get; set; }
    public int EpisodeId { get; set; }
    public int? CaregiverId { get; set; }
    public int? AgencyId { get; set; }
    public int? HospitalOrgId { get; set; }
    public int? SourceInvoiceId { get; set; }
    public CareMode ServiceMode { get; set; }
    public decimal OrgCutPercent { get; set; }
    public decimal OrgCutAmount { get; set; }
    public decimal StaffShare { get; set; }
    public decimal PlatformFeeAmount { get; set; }
    public string Number { get; set; } = string.Empty;
    public DateTime IssuedAt { get; set; } = DateTime.UtcNow;
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    public decimal HoursOrDays { get; set; }
    public decimal RateSnapshot { get; set; }
    public decimal SubTotal { get; set; }
    public decimal Tax { get; set; }
    public decimal Total { get; set; }
    public bool GstEnabledSnapshot { get; set; }
    public string? GstinSnapshot { get; set; }
    public string? LegalNameSnapshot { get; set; }
    public string SacSnapshot { get; set; } = "9993";
    public decimal CgstSnapshot { get; set; }
    public decimal SgstSnapshot { get; set; }
    public decimal IgstSnapshot { get; set; }
    public string? PanSnapshot { get; set; }
    public bool InterStateSnapshot { get; set; }
    public string? PlaceOfSupplySnapshot { get; set; }
    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Unpaid;
    public PaymentMode? PaymentMode { get; set; }
    public bool IsCommission { get; set; }
    public CareEpisode Episode { get; set; } = null!;
}

public class Rating
{
    public int Id { get; set; }
    public int EpisodeId { get; set; }
    public int Stars { get; set; }
    public string? Comment { get; set; }
    public string? RaterUserId { get; set; }
    public string RaterRole { get; set; } = AppRoles.Family;
    public DateTime At { get; set; } = DateTime.UtcNow;
    public CareEpisode Episode { get; set; } = null!;
}

public class ConsumableIssue
{
    public int Id { get; set; }
    public int AgencyId { get; set; }
    public int ElderId { get; set; }
    public string Item { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public DateTime At { get; set; } = DateTime.UtcNow;
}

public class AuditEvent
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public int? ElderId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string? Ip { get; set; }
    public DateTime At { get; set; } = DateTime.UtcNow;
}

public class WoundNote
{
    public int Id { get; set; }
    public int EpisodeId { get; set; }
    public string Note { get; set; } = string.Empty;
    public string AuthorUserId { get; set; } = string.Empty;
    public DateTime At { get; set; } = DateTime.UtcNow;
    public CareEpisode Episode { get; set; } = null!;
}

public class FamilyNotice
{
    public int Id { get; set; }
    public int FamilyId { get; set; }
    public string Message { get; set; } = string.Empty;
    public DateTime At { get; set; } = DateTime.UtcNow;
    public FamilyProfile Family { get; set; } = null!;
}

public class DeskTicket
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Kind { get; set; } = "grievance";
    public string Detail { get; set; } = string.Empty;
    public string Status { get; set; } = "open";
    public DateTime OpenedAt { get; set; } = DateTime.UtcNow;
    public DateTime? AcknowledgedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
}

public class AdminOtp
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string CodeHash { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public bool Used { get; set; }
}

public class PushSubscription
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Endpoint { get; set; } = string.Empty;
    public string P256dh { get; set; } = string.Empty;
    public string Auth { get; set; } = string.Empty;
}

public class ReminderLog
{
    public int Id { get; set; }
    public int ShiftId { get; set; }
    public string Channel { get; set; } = "whatsapp";
    public string Status { get; set; } = "skipped";
    public string? Detail { get; set; }
    public DateTime At { get; set; } = DateTime.UtcNow;
}

public class RegisterRole
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}

public class Country
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Iso2 { get; set; } = string.Empty;
    public ICollection<State> States { get; set; } = new List<State>();
}

public class State
{
    public int Id { get; set; }
    public int CountryId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public Country Country { get; set; } = null!;
    public ICollection<District> Districts { get; set; } = new List<District>();
}

public class District
{
    public int Id { get; set; }
    public int StateId { get; set; }
    public string Name { get; set; } = string.Empty;
    public State State { get; set; } = null!;
}

public class ReviewerCheck
{
    public int Id { get; set; }
    public string SubjectKind { get; set; } = string.Empty;
    public int SubjectId { get; set; }
    public string CheckKind { get; set; } = string.Empty;
    public bool Matched { get; set; }
    public string? Note { get; set; }
    public string ReviewerUserId { get; set; } = string.Empty;
    public DateTime At { get; set; } = DateTime.UtcNow;
}
