using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SevaSetu.Application.Common;
using SevaSetu.Application.Dtos;

namespace SevaSetu.Application.Services;

public class CareAccess
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _current;
    private readonly UserManager<ApplicationUser> _users;

    public CareAccess(IAppDbContext db, ICurrentUser current, UserManager<ApplicationUser> users)
    {
        _db = db;
        _current = current;
        _users = users;
    }

    public ICurrentUser Current => _current;

    public async Task AuditAsync(string action, int? elderId, CancellationToken ct)
    {
        _db.AuditEvents.Add(new AuditEvent { UserId = _current.UserId ?? "", ElderId = elderId, Action = action, Ip = _current.Ip });
        await _db.SaveChangesAsync(ct);
    }

    public string RequireUser() => _current.UserId ?? throw new AppException("Unauthorized.", 401);

    public async Task<FamilyProfile> RequireFamilyAsync(CancellationToken ct)
    {
        var id = RequireUser();
        return await _db.Families.Include(f => f.User).FirstOrDefaultAsync(f => f.UserId == id, ct)
            ?? throw new AppException("Family profile not found.", 403);
    }

    public async Task<CaregiverProfile> RequireCaregiverAsync(CancellationToken ct)
    {
        var id = RequireUser();
        return await _db.Caregivers.Include(c => c.User).Include(c => c.Agency)
            .FirstOrDefaultAsync(c => c.UserId == id, ct)
            ?? throw new AppException("Caregiver profile not found.", 403);
    }

    public async Task<Agency> RequireAgencyAsync(CancellationToken ct)
    {
        var caregiver = await RequireCaregiverAsync(ct);
        if (caregiver.AgencyId is null) throw new AppException("Agency login required.", 403);
        return await _db.Agencies.FirstAsync(a => a.Id == caregiver.AgencyId, ct);
    }

    public async Task<HospitalCoordinator> RequireHospitalAsync(CancellationToken ct)
    {
        var id = RequireUser();
        return await _db.HospitalCoordinators.Include(h => h.Hospital)
            .FirstOrDefaultAsync(h => h.UserId == id, ct)
            ?? throw new AppException("Hospital login required.", 403);
    }

    public void RequireAdmin()
    {
        if (_current.Role != AppRoles.PlatformAdmin) throw new AppException("Admin only.", 403);
    }

    public void RequireKycDesk()
    {
        if (_current.Role is not (AppRoles.PlatformAdmin or AppRoles.PlatformVerifier))
            throw new AppException("Verifier only.", 403);
    }

    public void RequireSupportDesk()
    {
        if (_current.Role is not (AppRoles.PlatformAdmin or AppRoles.PlatformSupport))
            throw new AppException("Support only.", 403);
    }

    public async Task<ElderDto> MyElderAsync(CancellationToken ct)
    {
        var id = RequireUser();
        var elder = await _db.Elders.FirstOrDefaultAsync(e => e.UserId == id, ct)
            ?? throw new AppException("Elder login is not linked.", 404);
        return MapElder(elder);
    }

    public async Task<CareEpisode> EnsureEpisodeAsync(int elderId, int? agencyId, CancellationToken ct)
    {
        var existing = await _db.Episodes.Include(e => e.HospitalPacket).FirstOrDefaultAsync(e => e.ElderId == elderId && e.Active, ct);
        if (existing is not null)
        {
            if (agencyId is int aid) existing.AgencyId = aid;
            return existing;
        }
        var e = new CareEpisode { ElderId = elderId, AgencyId = agencyId, StartDate = IndiaTime.Today, PlanTemplate = "general" };
        _db.Episodes.Add(e);
        await _db.SaveChangesAsync(ct);
        return e;
    }

    public async Task<string?> HourCapWarningAsync(int caregiverId, DateTime start, DateTime end, CancellationToken ct)
    {
        var dayStart = start.Date;
        var dayEnd = dayStart.AddDays(1);
        var slots = await _db.Shifts.Where(s => s.CaregiverId == caregiverId && s.Status == ShiftStatus.Planned && s.SlotStart < dayEnd && dayStart < s.SlotEnd)
            .Select(s => new { s.SlotStart, s.SlotEnd }).ToListAsync(ct);
        var hours = slots.Sum(s => (decimal)(s.SlotEnd - s.SlotStart).TotalHours);
        var next = hours + (decimal)(end - start).TotalHours;
        return next > 12 ? $"This shift would put the caregiver over 12 hours on {dayStart:yyyy-MM-dd} ({next:0.#} hours)." : null;
    }

    public async Task AssignAndShiftAsync(int episodeId, int caregiverId, DateTime start, DateTime end, CancellationToken ct)
    {
        var warning = await HourCapWarningAsync(caregiverId, start, end, ct);
        if (warning is not null)
            await AuditAsync("shift.hourcap", null, ct);
        _db.Assignments.Add(new Assignment { EpisodeId = episodeId, CaregiverId = caregiverId });
        var shift = new Shift { EpisodeId = episodeId, CaregiverId = caregiverId, SlotStart = start, SlotEnd = end };
        _db.Shifts.Add(shift);
        await _db.SaveChangesAsync(ct);
        _db.Visits.Add(new Visit { ShiftId = shift.Id, Status = VisitStatus.Scheduled });
        await _db.SaveChangesAsync(ct);
    }

    public async Task<bool> OverlapsAsync(int caregiverId, DateTime start, DateTime end, CancellationToken ct)
    {
        var busy = await _db.Shifts.AnyAsync(s => s.CaregiverId == caregiverId && s.Status == ShiftStatus.Planned && s.SlotStart < end && start < s.SlotEnd, ct);
        var blocked = await _db.CalendarBlocks.AnyAsync(b => b.CaregiverId == caregiverId && b.StartAt < end && start < b.EndAt, ct);
        return busy || blocked;
    }

    public async Task<CareEpisode> EnsureEpisodeAccessAsync(int episodeId, CancellationToken ct)
    {
        var e = await _db.Episodes.Include(x => x.Elder).Include(x => x.HospitalPacket)
            .FirstOrDefaultAsync(x => x.Id == episodeId, ct) ?? throw new AppException("Episode not found.", 404);
        if (_current.Role == AppRoles.Family)
        {
            var family = await RequireFamilyAsync(ct);
            if (e.Elder.FamilyId != family.Id) throw new AppException("Episode not found.", 404);
        }
        else if (_current.Role == AppRoles.Caregiver)
        {
            var cg = await RequireCaregiverAsync(ct);
            var ok = await _db.Assignments.AnyAsync(a => a.EpisodeId == e.Id && a.CaregiverId == cg.Id && a.Active, ct);
            if (!ok) throw new AppException("Episode not found.", 404);
        }
        else if (_current.Role == AppRoles.HospitalCoordinator)
        {
            var h = await RequireHospitalAsync(ct);
            if (e.HospitalOrgId != h.HospitalOrgId) throw new AppException("Episode not found.", 404);
        }
        else if (_current.Role == AppRoles.Elder)
        {
            var elder = await MyElderAsync(ct);
            if (e.ElderId != elder.Id) throw new AppException("Episode not found.", 404);
        }
        else if (_current.Role != AppRoles.PlatformAdmin && _current.Role != AppRoles.AgencyAdmin)
            throw new AppException("Episode not found.", 404);
        return e;
    }

    public static ElderDto MapElder(Elder e) =>
        new(e.Id, e.FullName, e.Age, e.Gender, e.Address, e.City, e.Conditions, e.Allergies, e.EmergencyContact, e.ConsentHealth, e.ConsentPhotos, LookupService.DisplayAadhaar(e.Aadhaar.Last4), e.Aadhaar.VerifiedAt, e.Aadhaar.VerifiedName);

    public static CareRequestDto MapRequest(CareRequest r, string elderName) =>
        new(r.Id, r.ElderId, elderName, r.CaregiverId, r.AgencyId, r.Mode, r.StartAt, r.EndAt, r.Notes, r.Status, r.InstantBook);

    public static InvoiceDto MapInvoice(Invoice i) =>
        new(i.Id, i.Number, i.Total, i.Tax, i.PaymentStatus, i.PaymentMode, i.GstEnabledSnapshot, i.IssuedAt, i.IsCommission,
            null, null, i.OrgCutPercent, i.OrgCutAmount, i.StaffShare, i.PlatformFeeAmount, i.ServiceMode);
}
