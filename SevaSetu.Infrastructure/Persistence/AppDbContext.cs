using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SevaSetu.Application.Common;

namespace SevaSetu.Infrastructure.Persistence;

public class AppDbContext : IdentityDbContext<ApplicationUser>, IAppDbContext, IKycStore, IVisitStore, IBillingStore
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<FamilyProfile> Families => Set<FamilyProfile>();
    public DbSet<Agency> Agencies => Set<Agency>();
    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<CaregiverProfile> Caregivers => Set<CaregiverProfile>();
    public DbSet<KycDocument> KycDocuments => Set<KycDocument>();
    public DbSet<CaregiverEducation> CaregiverEducations => Set<CaregiverEducation>();
    public DbSet<CaregiverExperience> CaregiverExperiences => Set<CaregiverExperience>();
    public DbSet<CarePhoto> CarePhotos => Set<CarePhoto>();
    public DbSet<HospitalOrg> Hospitals => Set<HospitalOrg>();
    public DbSet<HospitalCoordinator> HospitalCoordinators => Set<HospitalCoordinator>();
    public DbSet<Elder> Elders => Set<Elder>();
    public DbSet<CareEpisode> Episodes => Set<CareEpisode>();
    public DbSet<HospitalPacket> HospitalPackets => Set<HospitalPacket>();
    public DbSet<CareRequest> CareRequests => Set<CareRequest>();
    public DbSet<Assignment> Assignments => Set<Assignment>();
    public DbSet<Shift> Shifts => Set<Shift>();
    public DbSet<CalendarBlock> CalendarBlocks => Set<CalendarBlock>();
    public DbSet<Visit> Visits => Set<Visit>();
    public DbSet<CareLog> CareLogs => Set<CareLog>();
    public DbSet<AdlEntry> AdlEntries => Set<AdlEntry>();
    public DbSet<VitalLog> VitalLogs => Set<VitalLog>();
    public DbSet<MarLine> MarLines => Set<MarLine>();
    public DbSet<Incident> Incidents => Set<Incident>();
    public DbSet<SosEvent> SosEvents => Set<SosEvent>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<Rating> Ratings => Set<Rating>();
    public DbSet<ConsumableIssue> ConsumableIssues => Set<ConsumableIssue>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();
    public DbSet<PushSubscription> PushSubscriptions => Set<PushSubscription>();
    public DbSet<ReminderLog> ReminderLogs => Set<ReminderLog>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<RegisterRole> RegisterRoles => Set<RegisterRole>();
    public DbSet<Country> Countries => Set<Country>();
    public DbSet<State> States => Set<State>();
    public DbSet<District> Districts => Set<District>();
    public DbSet<OrgDocument> OrgDocuments => Set<OrgDocument>();
    public DbSet<ReviewerCheck> ReviewerChecks => Set<ReviewerCheck>();
    public DbSet<HospitalElderShare> HospitalElderShares => Set<HospitalElderShare>();
    public DbSet<DataAccessLog> DataAccessLogs => Set<DataAccessLog>();
    public DbSet<WoundNote> WoundNotes => Set<WoundNote>();
    public DbSet<FamilyNotice> FamilyNotices => Set<FamilyNotice>();
    public DbSet<DeskTicket> DeskTickets => Set<DeskTicket>();
    public DbSet<AdminOtp> AdminOtps => Set<AdminOtp>();
    public new DbSet<IdentityUserRole<string>> UserRoles => Set<IdentityUserRole<string>>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<FamilyProfile>(e =>
        {
            e.HasIndex(x => x.Phone).IsUnique();
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
        });
        builder.Entity<CaregiverProfile>(e =>
        {
            e.HasIndex(x => x.Phone);
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
            e.HasOne(x => x.Agency).WithMany(a => a.Staff).HasForeignKey(x => x.AgencyId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Hospital).WithMany().HasForeignKey(x => x.HospitalOrgId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.HourlyRate).HasPrecision(18, 2);
            e.Property(x => x.TwelveHourRate).HasPrecision(18, 2);
            e.Property(x => x.LiveInDayRate).HasPrecision(18, 2);
            e.Property(x => x.UpiId).HasMaxLength(100);
            e.Property(x => x.PayeeName).HasMaxLength(120);
            e.Property(x => x.PaymentNote).HasMaxLength(240);
            e.Property(x => x.PaymentQrKey).HasMaxLength(80);
            e.Property(x => x.CgstPercent).HasPrecision(5, 2);
            e.Property(x => x.SgstPercent).HasPrecision(5, 2);
            e.Property(x => x.IgstPercent).HasPrecision(5, 2);
            e.Property(x => x.InvoicePrefix).HasMaxLength(8);
            OwnsAadhaar(e, "Aadhaar");
        });
        builder.Entity<Agency>(e =>
        {
            e.Property(x => x.HourlyRate).HasPrecision(18, 2);
            e.Property(x => x.LiveInDayRate).HasPrecision(18, 2);
            e.Property(x => x.StaffCutPercent).HasPrecision(5, 2);
            e.Property(x => x.UpiId).HasMaxLength(100);
            e.Property(x => x.PayeeName).HasMaxLength(120);
            e.Property(x => x.PaymentNote).HasMaxLength(240);
            e.Property(x => x.PaymentQrKey).HasMaxLength(80);
            e.Property(x => x.CgstPercent).HasPrecision(5, 2);
            e.Property(x => x.SgstPercent).HasPrecision(5, 2);
            e.Property(x => x.IgstPercent).HasPrecision(5, 2);
            e.Property(x => x.InvoicePrefix).HasMaxLength(8);
            e.Property(x => x.EntityType).HasMaxLength(40);
            e.Property(x => x.AuthorisedPersonName).HasMaxLength(120);
            e.Property(x => x.AuthorisedPersonDesignation).HasMaxLength(80);
            e.Property(x => x.AuthorisedPersonMobile).HasMaxLength(20);
            e.Property(x => x.AuthorisedPersonEmail).HasMaxLength(120);
            OwnsAadhaar(e, "SignerAadhaar");
        });
        builder.Entity<HospitalOrg>(e =>
        {
            OwnsAadhaar(e, "SignerAadhaar");
            e.Property(x => x.EntityType).HasMaxLength(40);
            e.Property(x => x.AuthorisedPersonName).HasMaxLength(120);
            e.Property(x => x.AuthorisedPersonDesignation).HasMaxLength(80);
            e.Property(x => x.AuthorisedPersonMobile).HasMaxLength(20);
            e.Property(x => x.AuthorisedPersonEmail).HasMaxLength(120);
            e.Property(x => x.CgstPercent).HasPrecision(5, 2);
            e.Property(x => x.SgstPercent).HasPrecision(5, 2);
            e.Property(x => x.IgstPercent).HasPrecision(5, 2);
            e.Property(x => x.StaffCutPercent).HasPrecision(5, 2);
            e.Property(x => x.InvoicePrefix).HasMaxLength(8);
            e.Property(x => x.UpiId).HasMaxLength(100);
            e.Property(x => x.PayeeName).HasMaxLength(120);
            e.Property(x => x.PaymentNote).HasMaxLength(240);
            e.Property(x => x.PaymentQrKey).HasMaxLength(80);
        });
        builder.Entity<HospitalCoordinator>().HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
        builder.Entity<HospitalPacket>().HasOne(x => x.Episode).WithOne(e => e.HospitalPacket).HasForeignKey<HospitalPacket>(x => x.EpisodeId);
        builder.Entity<Visit>().HasOne(x => x.Shift).WithOne(s => s.Visit).HasForeignKey<Visit>(x => x.ShiftId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.Entity<Assignment>(e =>
        {
            e.HasOne(x => x.Episode).WithMany().HasForeignKey(x => x.EpisodeId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Caregiver).WithMany().HasForeignKey(x => x.CaregiverId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<Shift>(e =>
        {
            e.HasOne(x => x.Episode).WithMany().HasForeignKey(x => x.EpisodeId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Caregiver).WithMany().HasForeignKey(x => x.CaregiverId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<CareRequest>(e =>
        {
            e.HasOne(x => x.Elder).WithMany().HasForeignKey(x => x.ElderId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Caregiver).WithMany().HasForeignKey(x => x.CaregiverId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Agency).WithMany().HasForeignKey(x => x.AgencyId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<CareEpisode>(e =>
        {
            e.HasOne(x => x.Elder).WithMany(x => x.Episodes).HasForeignKey(x => x.ElderId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Agency).WithMany().HasForeignKey(x => x.AgencyId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<CareLog>().HasIndex(x => new { x.EpisodeId, x.LogDate });
        builder.Entity<VitalLog>().HasIndex(x => new { x.EpisodeId, x.LogDate });
        builder.Entity<Invoice>(e =>
        {
            e.HasOne(x => x.Episode).WithMany().HasForeignKey(x => x.EpisodeId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.RateSnapshot).HasPrecision(18, 2);
            e.Property(x => x.SubTotal).HasPrecision(18, 2);
            e.Property(x => x.Tax).HasPrecision(18, 2);
            e.Property(x => x.Total).HasPrecision(18, 2);
            e.Property(x => x.HoursOrDays).HasPrecision(18, 2);
            e.Property(x => x.OrgCutPercent).HasPrecision(5, 2);
            e.Property(x => x.OrgCutAmount).HasPrecision(18, 2);
            e.Property(x => x.StaffShare).HasPrecision(18, 2);
            e.Property(x => x.PlatformFeeAmount).HasPrecision(18, 2);
            e.Property(x => x.CgstSnapshot).HasPrecision(5, 2);
            e.Property(x => x.SgstSnapshot).HasPrecision(5, 2);
            e.Property(x => x.IgstSnapshot).HasPrecision(5, 2);
            e.Property(x => x.Number).HasMaxLength(32);
        });
        builder.Entity<VitalLog>(e =>
        {
            e.Property(x => x.Systolic).HasPrecision(8, 2);
            e.Property(x => x.Diastolic).HasPrecision(8, 2);
            e.Property(x => x.Pulse).HasPrecision(8, 2);
            e.Property(x => x.TempC).HasPrecision(8, 2);
            e.Property(x => x.Sugar).HasPrecision(8, 2);
        });
        builder.Entity<RefreshToken>().HasOne(x => x.User).WithMany(u => u.RefreshTokens).HasForeignKey(x => x.UserId);
        builder.Entity<Elder>(e =>
        {
            e.HasOne(x => x.Family).WithMany(f => f.Elders).HasForeignKey(x => x.FamilyId);
            e.HasIndex(x => x.UserId).IsUnique().HasFilter("[UserId] IS NOT NULL");
            OwnsAadhaar(e, "Aadhaar");
        });
        builder.Entity<CarePhoto>(e =>
        {
            e.HasOne(x => x.Episode).WithMany().HasForeignKey(x => x.EpisodeId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.BlobKey).HasMaxLength(260);
        });
        builder.Entity<RegisterRole>(e =>
        {
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.Code).HasMaxLength(40);
            e.Property(x => x.DisplayName).HasMaxLength(80);
        });
        builder.Entity<Country>(e =>
        {
            e.HasIndex(x => x.Iso2).IsUnique();
            e.Property(x => x.Name).HasMaxLength(80);
            e.Property(x => x.Iso2).HasMaxLength(2);
        });
        builder.Entity<State>(e =>
        {
            e.HasIndex(x => new { x.CountryId, x.Name }).IsUnique();
            e.HasOne(x => x.Country).WithMany(c => c.States).HasForeignKey(x => x.CountryId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Name).HasMaxLength(80);
            e.Property(x => x.Code).HasMaxLength(8);
        });
        builder.Entity<District>(e =>
        {
            e.HasIndex(x => new { x.StateId, x.Name }).IsUnique();
            e.HasOne(x => x.State).WithMany(s => s.Districts).HasForeignKey(x => x.StateId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Name).HasMaxLength(80);
        });
        ConfigureAddress(builder.Entity<FamilyProfile>());
        ConfigureAddress(builder.Entity<Agency>());
        ConfigureAddress(builder.Entity<CaregiverProfile>());
        ConfigureAddress(builder.Entity<HospitalOrg>());
        ConfigureAddress(builder.Entity<Elder>());
        builder.Entity<HospitalElderShare>(e =>
        {
            e.HasIndex(x => new { x.HospitalOrgId, x.ElderId }).IsUnique();
            e.HasOne(x => x.Hospital).WithMany().HasForeignKey(x => x.HospitalOrgId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Elder).WithMany(x => x.HospitalShares).HasForeignKey(x => x.ElderId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<CaregiverEducation>(e =>
        {
            e.Property(x => x.Qualification).HasMaxLength(200);
            e.Property(x => x.Institute).HasMaxLength(200);
            e.HasOne(x => x.Caregiver).WithMany(c => c.Education).HasForeignKey(x => x.CaregiverId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Document).WithMany().HasForeignKey(x => x.DocumentId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<CaregiverExperience>(e =>
        {
            e.Property(x => x.Employer).HasMaxLength(200);
            e.Property(x => x.RoleTitle).HasMaxLength(200);
            e.HasOne(x => x.Caregiver).WithMany(c => c.Experience).HasForeignKey(x => x.CaregiverId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Document).WithMany().HasForeignKey(x => x.DocumentId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<OrgDocument>(e =>
        {
            e.HasOne(x => x.Agency).WithMany(a => a.Documents).HasForeignKey(x => x.AgencyId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Hospital).WithMany(h => h.Documents).HasForeignKey(x => x.HospitalOrgId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<ReviewerCheck>(e =>
        {
            e.HasIndex(x => new { x.SubjectKind, x.SubjectId, x.CheckKind }).IsUnique();
            e.Property(x => x.SubjectKind).HasMaxLength(20);
            e.Property(x => x.CheckKind).HasMaxLength(40);
            e.Property(x => x.Note).HasMaxLength(400);
            e.Property(x => x.ReviewerUserId).HasMaxLength(450);
        });
    }

    private static void OwnsAadhaar<T>(EntityTypeBuilder<T> e, string last4Column)
        where T : class, IHasAadhaar
    {
        e.OwnsOne(x => x.Aadhaar, a =>
        {
            a.Property(p => p.Last4).HasColumnName(last4Column);
            a.Property(p => p.ReferenceId).HasColumnName("AadhaarRef");
            a.Property(p => p.VerifiedName).HasColumnName("AadhaarVerifiedName");
            a.Property(p => p.VerifiedAt).HasColumnName("AadhaarVerifiedAt");
            a.Property(p => p.Source).HasColumnName("AadhaarSource");
        });
        e.Navigation(x => x.Aadhaar).IsRequired();
    }

    private static void ConfigureAddress<T>(EntityTypeBuilder<T> e)
        where T : class, IHasPostalAddress
    {
        e.HasOne(x => x.Country).WithMany().HasForeignKey(x => x.CountryId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne(x => x.State).WithMany().HasForeignKey(x => x.StateId).OnDelete(DeleteBehavior.Restrict);
        e.HasOne(x => x.District).WithMany().HasForeignKey(x => x.DistrictId).OnDelete(DeleteBehavior.Restrict);
        e.Property(x => x.Pincode).HasMaxLength(6);
        e.Property(x => x.HouseNumber).HasMaxLength(40);
        e.Property(x => x.Line1).HasMaxLength(200);
        e.Property(x => x.Line2).HasMaxLength(200);
        e.Property(x => x.Nearby).HasMaxLength(200);
    }
}
