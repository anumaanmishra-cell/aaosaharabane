using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace SevaSetu.Application.Common;

public interface IKycStore
{
    DbSet<FamilyProfile> Families { get; }
    DbSet<Agency> Agencies { get; }
    DbSet<CaregiverProfile> Caregivers { get; }
    DbSet<KycDocument> KycDocuments { get; }
    DbSet<CaregiverEducation> CaregiverEducations { get; }
    DbSet<CaregiverExperience> CaregiverExperiences { get; }
    DbSet<HospitalOrg> Hospitals { get; }
    DbSet<HospitalCoordinator> HospitalCoordinators { get; }
    DbSet<Elder> Elders { get; }
    DbSet<CareEpisode> Episodes { get; }
    DbSet<CareLog> CareLogs { get; }
    DbSet<VitalLog> VitalLogs { get; }
    DbSet<MarLine> MarLines { get; }
    DbSet<Incident> Incidents { get; }
    DbSet<SosEvent> SosEvents { get; }
    DbSet<Invoice> Invoices { get; }
    DbSet<AuditEvent> AuditEvents { get; }
    DbSet<OrgDocument> OrgDocuments { get; }
    DbSet<ReviewerCheck> ReviewerChecks { get; }
    DbSet<DeskTicket> DeskTickets { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<DataAccessLog> DataAccessLogs { get; }
    DbSet<IdentityRole> Roles { get; }
    DbSet<IdentityUserRole<string>> UserRoles { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IVisitStore
{
    DbSet<FamilyProfile> Families { get; }
    DbSet<Agency> Agencies { get; }
    DbSet<Branch> Branches { get; }
    DbSet<CaregiverProfile> Caregivers { get; }
    DbSet<KycDocument> KycDocuments { get; }
    DbSet<CarePhoto> CarePhotos { get; }
    DbSet<HospitalOrg> Hospitals { get; }
    DbSet<HospitalCoordinator> HospitalCoordinators { get; }
    DbSet<Elder> Elders { get; }
    DbSet<CareEpisode> Episodes { get; }
    DbSet<HospitalPacket> HospitalPackets { get; }
    DbSet<CareRequest> CareRequests { get; }
    DbSet<Assignment> Assignments { get; }
    DbSet<Shift> Shifts { get; }
    DbSet<CalendarBlock> CalendarBlocks { get; }
    DbSet<Visit> Visits { get; }
    DbSet<CareLog> CareLogs { get; }
    DbSet<AdlEntry> AdlEntries { get; }
    DbSet<VitalLog> VitalLogs { get; }
    DbSet<MarLine> MarLines { get; }
    DbSet<Incident> Incidents { get; }
    DbSet<SosEvent> SosEvents { get; }
    DbSet<Invoice> Invoices { get; }
    DbSet<Rating> Ratings { get; }
    DbSet<ConsumableIssue> ConsumableIssues { get; }
    DbSet<AuditEvent> AuditEvents { get; }
    DbSet<PushSubscription> PushSubscriptions { get; }
    DbSet<HospitalElderShare> HospitalElderShares { get; }
    DbSet<ReviewerCheck> ReviewerChecks { get; }
    DbSet<WoundNote> WoundNotes { get; }
    DbSet<FamilyNotice> FamilyNotices { get; }
    DatabaseFacade Database { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IBillingStore
{
    DbSet<Agency> Agencies { get; }
    DbSet<CaregiverProfile> Caregivers { get; }
    DbSet<HospitalOrg> Hospitals { get; }
    DbSet<HospitalCoordinator> HospitalCoordinators { get; }
    DbSet<Elder> Elders { get; }
    DbSet<FamilyProfile> Families { get; }
    DbSet<CareEpisode> Episodes { get; }
    DbSet<Assignment> Assignments { get; }
    DbSet<Shift> Shifts { get; }
    DbSet<Invoice> Invoices { get; }
    DbSet<State> States { get; }
    DbSet<AuditEvent> AuditEvents { get; }
    DbSet<ReviewerCheck> ReviewerChecks { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IAppDbContext
{
    DbSet<FamilyProfile> Families { get; }
    DbSet<Agency> Agencies { get; }
    DbSet<Branch> Branches { get; }
    DbSet<CaregiverProfile> Caregivers { get; }
    DbSet<KycDocument> KycDocuments { get; }
    DbSet<CarePhoto> CarePhotos { get; }
    DbSet<HospitalOrg> Hospitals { get; }
    DbSet<HospitalCoordinator> HospitalCoordinators { get; }
    DbSet<Elder> Elders { get; }
    DbSet<CareEpisode> Episodes { get; }
    DbSet<HospitalPacket> HospitalPackets { get; }
    DbSet<CareRequest> CareRequests { get; }
    DbSet<Assignment> Assignments { get; }
    DbSet<Shift> Shifts { get; }
    DbSet<CalendarBlock> CalendarBlocks { get; }
    DbSet<Visit> Visits { get; }
    DbSet<CareLog> CareLogs { get; }
    DbSet<AdlEntry> AdlEntries { get; }
    DbSet<VitalLog> VitalLogs { get; }
    DbSet<MarLine> MarLines { get; }
    DbSet<Incident> Incidents { get; }
    DbSet<SosEvent> SosEvents { get; }
    DbSet<Invoice> Invoices { get; }
    DbSet<Rating> Ratings { get; }
    DbSet<ConsumableIssue> ConsumableIssues { get; }
    DbSet<AuditEvent> AuditEvents { get; }
    DbSet<PushSubscription> PushSubscriptions { get; }
    DbSet<ReminderLog> ReminderLogs { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<RegisterRole> RegisterRoles { get; }
    DbSet<Country> Countries { get; }
    DbSet<State> States { get; }
    DbSet<District> Districts { get; }
    DbSet<OrgDocument> OrgDocuments { get; }
    DbSet<ReviewerCheck> ReviewerChecks { get; }
    DbSet<HospitalElderShare> HospitalElderShares { get; }
    DbSet<DataAccessLog> DataAccessLogs { get; }
    DbSet<WoundNote> WoundNotes { get; }
    DbSet<FamilyNotice> FamilyNotices { get; }
    DbSet<DeskTicket> DeskTickets { get; }
    DbSet<AdminOtp> AdminOtps { get; }
    DbSet<IdentityRole> Roles { get; }
    DbSet<IdentityUserRole<string>> UserRoles { get; }
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IPhotoStore
{
    Task<(string Key, string ContentType)> SaveAsync(Stream content, CancellationToken ct, bool allowPdf = false);
    Task<(Stream Content, string ContentType)?> OpenAsync(string key, CancellationToken ct);
    Task DeleteAsync(string key, CancellationToken ct);
}

public interface IFileScanner
{
    Task ScanAsync(byte[] content, CancellationToken ct);
}

public interface IOtpNotifier
{
    bool IsConfigured { get; }
    Task SendLoginCodeAsync(ApplicationUser user, string code, CancellationToken ct);
    Task SendPasswordResetAsync(ApplicationUser user, string resetToken, CancellationToken ct);
}

public class AppException : Exception
{
    public int StatusCode { get; }
    public AppException(string message, int statusCode = 400) : base(message) => StatusCode = statusCode;
}

public interface ICurrentUser
{
    string? UserId { get; }
    string? Role { get; }
    string? Ip { get; }
}

public static class IndiaTime
{
    private static readonly TimeZoneInfo Zone = Resolve();

    private static TimeZoneInfo Resolve()
    {
        foreach (var id in new[] { "India Standard Time", "Asia/Kolkata" })
        {
            if (TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zone))
                return zone;
        }
        return TimeZoneInfo.Utc;
    }

    public static DateTime Now => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Zone);
    public static DateTime Today => Now.Date;
    public static DateTime ToUtc(DateTime localUnspecified) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(localUnspecified, DateTimeKind.Unspecified), Zone);
}
