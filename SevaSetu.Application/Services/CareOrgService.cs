using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SevaSetu.Application.Common;
using SevaSetu.Application.Dtos;

namespace SevaSetu.Application.Services;

public class CareOrgService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _current;
    private readonly UserManager<ApplicationUser> _users;
    private readonly LookupService _lookup;
    private readonly CareAccess _care;
    private readonly KycService _kyc;

    public CareOrgService(IAppDbContext db, ICurrentUser current, UserManager<ApplicationUser> users, LookupService lookup, CareAccess care, KycService kyc)
    {
        _db = db;
        _current = current;
        _users = users;
        _lookup = lookup;
        _care = care;
        _kyc = kyc;
    }

    public record OrgScope(int? AgencyId, int? HospitalOrgId);

    public async Task<OrgScope> RequireOrgAsync(CancellationToken ct)
    {
        if (_current.Role == AppRoles.AgencyAdmin)
        {
            var agency = await _care.RequireAgencyAsync(ct);
            if (agency.Suspended) throw new AppException("This organisation is suspended.", 403);
            return new OrgScope(agency.Id, null);
        }
        if (_current.Role == AppRoles.HospitalCoordinator)
        {
            var h = await _care.RequireHospitalAsync(ct);
            if (h.Hospital.Suspended) throw new AppException("This organisation is suspended.", 403);
            return new OrgScope(null, h.HospitalOrgId);
        }
        throw new AppException("Agency or hospital login required.", 403);
    }

    public async Task SaveOpsAsync(OrgOpsRequest req, CancellationToken ct)
    {
        var org = await RequireOrgAsync(ct);
        if (org.AgencyId is int aid)
        {
            var row = await _db.Agencies.FirstAsync(a => a.Id == aid, ct);
            row.ManpowerLicence = req.ManpowerLicence?.Trim();
            row.SlaNote = req.SlaNote?.Trim();
        }
        else
        {
            var row = await _db.Hospitals.FirstAsync(h => h.Id == org.HospitalOrgId, ct);
            row.ManpowerLicence = req.ManpowerLicence?.Trim();
            row.SlaNote = req.SlaNote?.Trim();
        }
        await _db.SaveChangesAsync(ct);
    }

    public async Task<object> OpsAsync(CancellationToken ct)
    {
        var org = await RequireOrgAsync(ct);
        if (org.AgencyId is int aid)
        {
            var row = await _db.Agencies.FirstAsync(a => a.Id == aid, ct);
            return new { row.ManpowerLicence, row.SlaNote, row.Suspended };
        }
        var hospital = await _db.Hospitals.FirstAsync(h => h.Id == org.HospitalOrgId, ct);
        return new { hospital.ManpowerLicence, hospital.SlaNote, hospital.Suspended };
    }

    public Task<string?> HourWarningAsync(int caregiverId, DateTime start, DateTime end, CancellationToken ct) =>
        _care.HourCapWarningAsync(caregiverId, start, end, ct);

    public IQueryable<CaregiverProfile> StaffQuery(OrgScope org) =>
        _db.Caregivers.Include(c => c.User).Where(c =>
            (org.AgencyId != null && c.AgencyId == org.AgencyId) ||
            (org.HospitalOrgId != null && c.HospitalOrgId == org.HospitalOrgId));

    public bool OwnsStaff(CaregiverProfile c, OrgScope org) =>
        (org.AgencyId != null && c.AgencyId == org.AgencyId) ||
        (org.HospitalOrgId != null && c.HospitalOrgId == org.HospitalOrgId);

    public async Task<List<StaffDto>> StaffAsync(CancellationToken ct)
    {
        var org = await RequireOrgAsync(ct);
        return await StaffQuery(org)
            .Select(c => new StaffDto(c.Id, c.User.FullName, c.Kind, c.KycStatus, c.Phone))
            .ToListAsync(ct);
    }

    public async Task<OrgStaffCreatedDto> AddStaffAsync(RegisterCaregiverRequest req, CancellationToken ct)
    {
        var org = await RequireOrgAsync(ct);
        var addr = await _lookup.ResolveAddressAsync(req.Address, ct);
        LookupService.RequireClinicalCouncil(req.Kind, req.CouncilName, req.CouncilNumber, req.CouncilExpiry);
        var pan = LookupService.RequirePan(req.Pan);
        var id = LookupService.RequireIdentity(req.Aadhaar, req.AadhaarConsent, req.IdKind, req.AltIdNumber);
        var phone = AuthService.NormalizePhone(req.Phone);
        if (phone.Length < 8) throw new AppException("Valid mobile number is required.");
        if (await _users.Users.AnyAsync(u => u.PhoneNumber == phone, ct))
            throw new AppException("This mobile number is already registered.");
        var email = AuthService.PhoneEmail(phone);
        var user = new ApplicationUser
        {
            UserName = phone,
            Email = email,
            FullName = req.FullName.Trim(),
            PhoneNumber = phone,
            EmailConfirmed = true,
            LockoutEnabled = true
        };
        var result = await _users.CreateAsync(user, req.Password);
        if (!result.Succeeded)
            throw new AppException(string.Join("; ", result.Errors.Select(e => e.Description)));
        await _users.AddToRoleAsync(user, AppRoles.Caregiver);
        var profile = new CaregiverProfile
        {
            UserId = user.Id,
            Phone = phone,
            Kind = req.Kind,
            Years = req.Years <= 0 ? 1 : req.Years,
            Languages = string.IsNullOrWhiteSpace(req.Languages) ? "Hindi, English" : req.Languages.Trim(),
            Gender = req.Gender,
            HourlyRate = req.HourlyRate <= 0 ? 300 : req.HourlyRate,
            LiveInOk = req.LiveInOk,
            KycStatus = KycStatus.Pending,
            Pan = pan,
            Aadhaar = AadhaarCheck.FromLast4(id.AadhaarLast4),
            AadhaarConsent = req.AadhaarConsent && id.AadhaarLast4 != null,
            IdKind = id.Kind,
            AltIdNumber = id.AltId,
            CouncilName = string.IsNullOrWhiteSpace(req.CouncilName) ? null : req.CouncilName.Trim(),
            CouncilNumber = string.IsNullOrWhiteSpace(req.CouncilNumber) ? null : req.CouncilNumber.Trim(),
            CouncilExpiry = req.CouncilExpiry,
            Nuid = LookupService.OptionalNuid(req.Kind, req.Nuid),
            Address = LookupService.FormatLine(addr),
            AgencyId = org.AgencyId,
            HospitalOrgId = org.HospitalOrgId
        };
        LookupService.ApplyAddress(profile, addr);
        _db.Caregivers.Add(profile);
        await _db.SaveChangesAsync(ct);
        return new OrgStaffCreatedDto(profile.Id, user.FullName, phone);
    }

    public async Task<List<AdminKycQueueDto>> KycQueueAsync(CancellationToken ct)
    {
        var org = await RequireOrgAsync(ct);
        return await StaffQuery(org)
            .Where(c => c.KycStatus == KycStatus.Pending)
            .Select(c => new AdminKycQueueDto(c.Id, c.User.FullName, c.Phone, c.City, c.Kind, c.Documents.Count()))
            .ToListAsync(ct);
    }

    public async Task<AdminKycPackDto> KycPackAsync(int caregiverId, CancellationToken ct)
    {
        var org = await RequireOrgAsync(ct);
        var cg = await _db.Caregivers.Include(c => c.User).Include(c => c.Documents)
            .Include(c => c.Education).Include(c => c.Experience)
            .Include(c => c.Country).Include(c => c.State).Include(c => c.District)
            .FirstOrDefaultAsync(c => c.Id == caregiverId, ct)
            ?? throw new AppException("Not found.", 404);
        if (!OwnsStaff(cg, org)) throw new AppException("Not found.", 404);
        var docs = cg.Documents.OrderByDescending(d => d.Id).Select(d => new KycDocDto(d.Id, d.Kind, d.Label, d.ContentType, false)).ToList();
        return KycService.MapKycPack(cg, docs, await _kyc.LoadCheckDtosAsync(ReviewerSubjects.Caregiver, cg.Id, ct));
    }

    public async Task<List<ReviewerCheckDto>> SaveKycCheckAsync(int caregiverId, ReviewerCheckRequest req, CancellationToken ct)
    {
        await OwnStaffAsync(caregiverId, ct);
        await _kyc.SaveCaregiverCheckForOrgAsync(caregiverId, req, ct);
        return await _kyc.LoadCheckDtosAsync(ReviewerSubjects.Caregiver, caregiverId, ct);
    }

    public async Task SetKycAsync(int caregiverId, KycDecisionRequest req, CancellationToken ct)
    {
        var org = await RequireOrgAsync(ct);
        var cg = await _db.Caregivers.Include(c => c.Documents).Include(c => c.Education).Include(c => c.Experience)
            .FirstOrDefaultAsync(c => c.Id == caregiverId, ct)
            ?? throw new AppException("Not found.", 404);
        if (!OwnsStaff(cg, org)) throw new AppException("Not found.", 404);
        if (req.Status is not (KycStatus.Passed or KycStatus.Failed))
            throw new AppException("Use Pass or Fail.");
        if (req.Status == KycStatus.Failed && string.IsNullOrWhiteSpace(req.Reason))
            throw new AppException("Write a reason when KYC fails.");
        if (req.Status == KycStatus.Passed)
            KycService.AssertPassCaregiver(cg, await _kyc.LoadChecksAsync(ReviewerSubjects.Caregiver, cg.Id, ct));
        cg.KycStatus = req.Status;
        cg.KycReason = req.Status == KycStatus.Failed ? req.Reason!.Trim() : null;
        if (req.Status == KycStatus.Failed)
            await _kyc.ClearChecksAsync(ReviewerSubjects.Caregiver, cg.Id, ct);
        await _db.SaveChangesAsync(ct);
        await _care.AuditAsync(req.Status == KycStatus.Passed ? "org.kyc.pass" : "org.kyc.fail", null, ct);
    }

    public async Task<CaregiverProfile> OwnStaffAsync(int caregiverId, CancellationToken ct)
    {
        var org = await RequireOrgAsync(ct);
        var cg = await _db.Caregivers.FirstOrDefaultAsync(c => c.Id == caregiverId, ct)
            ?? throw new AppException("Not found.", 404);
        if (!OwnsStaff(cg, org)) throw new AppException("Not found.", 404);
        return cg;
    }

    public async Task UploadStaffKycAsync(int caregiverId, string kind, Stream content, CancellationToken ct)
    {
        await OwnStaffAsync(caregiverId, ct);
        await _kyc.UploadKycDocumentForAsync(caregiverId, kind, content, ct);
    }

    public async Task AddStaffEducationAsync(int caregiverId, string qualification, string institute, int year, Stream content, CancellationToken ct)
    {
        await OwnStaffAsync(caregiverId, ct);
        await _kyc.AddEducationForAsync(caregiverId, qualification, institute, year, content, ct);
    }

    public async Task ConfirmStaffEducationAsync(int caregiverId, int id, CancellationToken ct)
    {
        await OwnStaffAsync(caregiverId, ct);
        await _kyc.ConfirmEducationForAsync(caregiverId, id, ct);
    }

    public async Task AddStaffExperienceAsync(int caregiverId, string employer, string roleTitle, DateTime startedOn, DateTime? endedOn, Stream content, CancellationToken ct)
    {
        await OwnStaffAsync(caregiverId, ct);
        await _kyc.AddExperienceForAsync(caregiverId, employer, roleTitle, startedOn, endedOn, content, ct);
    }

    public async Task ConfirmStaffExperienceAsync(int caregiverId, int id, CancellationToken ct)
    {
        await OwnStaffAsync(caregiverId, ct);
        await _kyc.ConfirmExperienceForAsync(caregiverId, id, ct);
    }

    public async Task SetStaffFresherAsync(int caregiverId, bool isFresher, CancellationToken ct)
    {
        await OwnStaffAsync(caregiverId, ct);
        await _kyc.SetFresherForAsync(caregiverId, isFresher, ct);
    }

    public async Task UpdateStaffLicenceAsync(int caregiverId, PracticeLicenceRequest req, CancellationToken ct)
    {
        await OwnStaffAsync(caregiverId, ct);
        await _kyc.UpdatePracticeLicenceForAsync(caregiverId, req, ct);
    }

    public async Task<AadhaarCheckDto> SubmitStaffOfflineKycAsync(int caregiverId, byte[] payload, string? shareCode, CancellationToken ct)
    {
        await OwnStaffAsync(caregiverId, ct);
        return await _kyc.SubmitOfflineKycForAsync(caregiverId, payload, shareCode, ct);
    }

    public async Task AssertOwnsKycDocAsync(int docId, CancellationToken ct)
    {
        var org = await RequireOrgAsync(ct);
        var row = await _db.KycDocuments.Include(d => d.Caregiver).FirstOrDefaultAsync(d => d.Id == docId, ct)
            ?? throw new AppException("Document not found.", 404);
        if (!OwnsStaff(row.Caregiver, org)) throw new AppException("Document not found.", 404);
    }

    public async Task<List<OrgElderPickDto>> SearchEldersAsync(string? q, CancellationToken ct)
    {
        var org = await RequireOrgAsync(ct);
        var term = (q ?? "").Trim();
        if (term.Length < 2) return [];
        var rows = _db.Elders.Include(e => e.Family).ThenInclude(f => f.User).AsQueryable();
        if (org.HospitalOrgId is int hid)
            rows = rows.Where(e => e.HospitalShares.Any(s => s.HospitalOrgId == hid));
        return await rows
            .Where(e => e.FullName.Contains(term) || (e.Family.User.FullName.Contains(term)))
            .OrderBy(e => e.FullName)
            .Take(20)
            .Select(e => new OrgElderPickDto(e.Id, e.FullName, e.Age, e.City, e.FamilyId, e.Family.User.FullName))
            .ToListAsync(ct);
    }

    public async Task<List<OrgFamilyPickDto>> SearchFamiliesAsync(string? q, CancellationToken ct)
    {
        await RequireOrgAsync(ct);
        var term = (q ?? "").Trim();
        if (term.Length < 2) return [];
        var families = await _db.Families.Include(f => f.User).Include(f => f.Elders)
            .Where(f => f.User.FullName.Contains(term) || f.Phone.Contains(term))
            .OrderBy(f => f.User.FullName)
            .Take(20)
            .ToListAsync(ct);
        return families.Select(f => new OrgFamilyPickDto(
            f.Id,
            f.User.FullName,
            f.Phone,
            f.Elders.Select(e => new OrgElderPickDto(e.Id, e.FullName, e.Age, e.City, f.Id, f.User.FullName)).ToList()
        )).ToList();
    }

    public async Task AssignAsync(OrgAssignRequest req, CancellationToken ct)
    {
        var org = await RequireOrgAsync(ct);
        if (req.EndAt <= req.StartAt) throw new AppException("Shift end must be after start.");
        var elder = await _db.Elders.FirstOrDefaultAsync(e => e.Id == req.ElderId, ct)
            ?? throw new AppException("Elder not found.", 404);
        if (org.HospitalOrgId is int hid && !await _db.HospitalElderShares.AnyAsync(s => s.ElderId == elder.Id && s.HospitalOrgId == hid, ct))
            throw new AppException("The family has not shared this elder with your hospital.");
        var cg = await _db.Caregivers.Include(c => c.User).Include(c => c.Documents).FirstOrDefaultAsync(c => c.Id == req.CaregiverId, ct)
            ?? throw new AppException("Caregiver not found.", 404);
        if (!OwnsStaff(cg, org)) throw new AppException("That caregiver is not on your staff.", 403);
        KycService.RequireAssignReady(cg, await _kyc.LoadChecksAsync(ReviewerSubjects.Caregiver, cg.Id, ct));
        if (await OverlapsAsync(cg.Id, req.StartAt, req.EndAt, ct))
            throw new AppException("That slot overlaps another shift.");

        var episode = await _db.Episodes.Include(e => e.HospitalPacket).FirstOrDefaultAsync(e => e.ElderId == elder.Id && e.Active, ct);
        if (episode is null)
        {
            episode = new CareEpisode
            {
                ElderId = elder.Id,
                AgencyId = org.AgencyId,
                HospitalOrgId = org.HospitalOrgId,
                StartDate = IndiaTime.Today,
                PlanTemplate = "general"
            };
            _db.Episodes.Add(episode);
            await _db.SaveChangesAsync(ct);
        }
        else
        {
            if (org.AgencyId is int aid) episode.AgencyId = aid;
            if (org.HospitalOrgId is not null) episode.HospitalOrgId = org.HospitalOrgId;
        }

        var active = await _db.Assignments.AnyAsync(a => a.EpisodeId == episode.Id && a.CaregiverId == cg.Id && a.Active, ct);
        if (!active)
            _db.Assignments.Add(new Assignment { EpisodeId = episode.Id, CaregiverId = cg.Id });
        var shift = new Shift { EpisodeId = episode.Id, CaregiverId = cg.Id, SlotStart = req.StartAt, SlotEnd = req.EndAt };
        _db.Shifts.Add(shift);
        await _db.SaveChangesAsync(ct);
        _db.Visits.Add(new Visit { ShiftId = shift.Id, Status = VisitStatus.Scheduled });
        await _db.SaveChangesAsync(ct);
    }

    public async Task<List<OrgVisitDto>> VisitsAsync(int? caregiverId, int? elderId, DateTime? from, DateTime? to, VisitStatus? status, CancellationToken ct)
    {
        var org = await RequireOrgAsync(ct);
        var staffIds = await StaffQuery(org).Select(c => c.Id).ToListAsync(ct);
        var q = _db.Visits
            .Include(v => v.Shift).ThenInclude(s => s.Caregiver).ThenInclude(c => c.User)
            .Include(v => v.Shift).ThenInclude(s => s.Episode).ThenInclude(e => e.Elder).ThenInclude(e => e.Family).ThenInclude(f => f.User)
            .Where(v => staffIds.Contains(v.Shift.CaregiverId));
        if (caregiverId is int cid) q = q.Where(v => v.Shift.CaregiverId == cid);
        if (elderId is int eid) q = q.Where(v => v.Shift.Episode.ElderId == eid);
        if (from is DateTime f) q = q.Where(v => v.Shift.SlotStart >= f);
        if (to is DateTime t) q = q.Where(v => v.Shift.SlotStart < t);
        if (status is VisitStatus st) q = q.Where(v => v.Status == st);
        return await q.OrderByDescending(v => v.Shift.SlotStart).Take(100)
            .Select(v => new OrgVisitDto(
                v.Id, v.ShiftId,
                v.Shift.Episode.Elder.FullName,
                v.Shift.Episode.Elder.Family.User.FullName,
                v.Shift.Caregiver.User.FullName,
                v.Shift.SlotStart, v.Shift.SlotEnd,
                v.Status, v.CheckInAt, v.CheckOutAt, v.Note))
            .ToListAsync(ct);
    }

    public async Task<List<OrgFeedbackDto>> FeedbackAsync(int? caregiverId, string? q, CancellationToken ct)
    {
        var org = await RequireOrgAsync(ct);
        var staffIds = await StaffQuery(org).Select(c => c.Id).ToListAsync(ct);
        var rows = _db.Ratings
            .Include(r => r.Episode).ThenInclude(e => e.Elder)
            .Where(r => _db.Assignments.Any(a => a.EpisodeId == r.EpisodeId && staffIds.Contains(a.CaregiverId)));
        if (caregiverId is int cid)
            rows = rows.Where(r => _db.Assignments.Any(a => a.EpisodeId == r.EpisodeId && a.CaregiverId == cid));
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            rows = rows.Where(r => r.Episode.Elder.FullName.Contains(term) || (r.Comment != null && r.Comment.Contains(term)));
        }
        var list = await rows.OrderByDescending(r => r.At).Take(100).ToListAsync(ct);
        var userIds = list.Select(r => r.RaterUserId).OfType<string>().Where(id => id.Length > 0).Distinct().ToList();
        var users = await _users.Users.Where(u => userIds.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.FullName, ct);
        var staff = await StaffQuery(org).ToListAsync(ct);
        var assigns = await _db.Assignments.Where(a => staffIds.Contains(a.CaregiverId)).ToListAsync(ct);
        return list.Select(r =>
        {
            var assigned = assigns.Where(a => a.EpisodeId == r.EpisodeId).Select(a => a.CaregiverId).ToList();
            if (caregiverId is int cid2) assigned = assigned.Where(id => id == cid2).ToList();
            var cgName = staff.FirstOrDefault(s => assigned.Contains(s.Id))?.User.FullName ?? "Caregiver";
            var rater = r.RaterUserId != null && users.TryGetValue(r.RaterUserId, out var n) ? n : r.RaterRole;
            return new OrgFeedbackDto(r.Id, r.Stars, r.Comment, r.RaterRole, rater ?? r.RaterRole, r.Episode.Elder.FullName, cgName, r.At);
        }).ToList();
    }

    public async Task<List<InvoiceDto>> InvoicesAsync(string? q, PaymentStatus? paymentStatus, int? elderId, CancellationToken ct)
    {
        var org = await RequireOrgAsync(ct);
        var staffIds = await StaffQuery(org).Select(c => c.Id).ToListAsync(ct);
        var rows = _db.Invoices
            .Include(i => i.Episode).ThenInclude(e => e.Elder).ThenInclude(e => e.Family).ThenInclude(f => f.User)
            .Where(i =>
                (org.AgencyId != null && i.AgencyId == org.AgencyId) ||
                (org.HospitalOrgId != null && (i.HospitalOrgId == org.HospitalOrgId || i.Episode.HospitalOrgId == org.HospitalOrgId)) ||
                (i.CaregiverId != null && staffIds.Contains(i.CaregiverId.Value)));
        if (paymentStatus is PaymentStatus ps) rows = rows.Where(i => i.PaymentStatus == ps);
        if (elderId is int eid) rows = rows.Where(i => i.Episode.ElderId == eid);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            rows = rows.Where(i =>
                i.Episode.Elder.FullName.Contains(term) ||
                i.Episode.Elder.Family.User.FullName.Contains(term) ||
                i.Number.Contains(term));
        }
        return await rows.OrderByDescending(i => i.Id).Take(100)
            .Select(i => new InvoiceDto(
                i.Id, i.Number, i.Total, i.Tax, i.PaymentStatus, i.PaymentMode, i.GstEnabledSnapshot, i.IssuedAt, i.IsCommission,
                i.Episode.Elder.FullName, i.Episode.Elder.Family.User.FullName,
                i.OrgCutPercent, i.OrgCutAmount, i.StaffShare, i.PlatformFeeAmount, i.ServiceMode, false, null, null, null))
            .ToListAsync(ct);
    }

    private async Task<bool> OverlapsAsync(int caregiverId, DateTime start, DateTime end, CancellationToken ct)
    {
        var busy = await _db.Shifts.AnyAsync(s => s.CaregiverId == caregiverId && s.Status == ShiftStatus.Planned && s.SlotStart < end && start < s.SlotEnd, ct);
        var blocked = await _db.CalendarBlocks.AnyAsync(b => b.CaregiverId == caregiverId && b.StartAt < end && start < b.EndAt, ct);
        return busy || blocked;
    }
}
