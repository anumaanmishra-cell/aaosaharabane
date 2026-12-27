using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SevaSetu.Application.Common;
using SevaSetu.Application.Dtos;

namespace SevaSetu.Application.Services;

public class VisitService
{
    private readonly IVisitStore _db;
    private readonly CareAccess _access;
    private readonly UserManager<ApplicationUser> _users;
    private readonly IPhotoStore _photos;

    public VisitService(IVisitStore db, CareAccess access, UserManager<ApplicationUser> users, IPhotoStore photos)
    {
        _db = db;
        _access = access;
        _users = users;
        _photos = photos;
    }

    public async Task<List<DirectoryCaregiverDto>> SearchCaregiversAsync(string? city, CaregiverKind? kind, string? q, CancellationToken ct)
    {
        var listQuery = _db.Caregivers.AsNoTracking()
            .Where(c => c.KycStatus == KycStatus.Passed && c.User.IsActive && c.AgencyId == null && c.HospitalOrgId == null);
        if (!string.IsNullOrWhiteSpace(city)) listQuery = listQuery.Where(c => c.City.Contains(city));
        if (kind is not null) listQuery = listQuery.Where(c => c.Kind == kind);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            listQuery = listQuery.Where(c =>
                c.User.FullName.Contains(term) ||
                c.City.Contains(term) ||
                c.Languages.Contains(term));
        }
        var list = await listQuery.Select(c => new
        {
            c.Id,
            Name = c.User.FullName,
            c.City,
            c.Kind,
            c.Languages,
            c.Gender,
            c.HourlyRate,
            c.TwelveHourRate,
            c.LiveInDayRate,
            c.LiveInOk,
            c.CouncilNumber,
            Police = c.Documents.Any(d => d.Kind == "Police"),
            c.BackgroundCheckFlag
        }).Take(50).ToListAsync(ct);
        var cgIds = list.Select(c => c.Id).ToList();
        var assign = await _db.Assignments.AsNoTracking().Where(a => cgIds.Contains(a.CaregiverId))
            .Select(a => new { a.CaregiverId, a.EpisodeId }).ToListAsync(ct);
        var epIds = assign.Select(a => a.EpisodeId).Distinct().ToList();
        var ratings = await _db.Ratings.AsNoTracking().Where(r => epIds.Contains(r.EpisodeId))
            .Select(r => new { r.EpisodeId, r.Stars }).ToListAsync(ct);
        return list.Select(c =>
        {
            var myEps = assign.Where(a => a.CaregiverId == c.Id).Select(a => a.EpisodeId).ToHashSet();
            var mine = ratings.Where(r => myEps.Contains(r.EpisodeId)).Select(r => r.Stars).ToList();
            double? avg = mine.Count == 0 ? null : Math.Round(mine.Average(), 1);
            return new DirectoryCaregiverDto(c.Id, c.Name, c.City, c.Kind, c.Languages, c.Gender, c.HourlyRate, c.LiveInDayRate, c.LiveInOk, avg, null, null, true, CareKinds.IsClinical(c.Kind) && !string.IsNullOrWhiteSpace(c.CouncilNumber), c.Police || c.BackgroundCheckFlag, c.TwelveHourRate);
        }).ToList();
    }

    public async Task<List<DirectoryAgencyDto>> SearchAgenciesAsync(string? city, string? q, CancellationToken ct)
    {
        var listQuery = _db.Agencies.Where(a => a.KycStatus == KycStatus.Passed && !a.Suspended);
        if (!string.IsNullOrWhiteSpace(city)) listQuery = listQuery.Where(a => a.City.Contains(city));
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            listQuery = listQuery.Where(a => a.Name.Contains(term) || a.City.Contains(term));
        }
        return await listQuery.Select(a => new DirectoryAgencyDto(a.Id, a.Name, a.City, a.HourlyRate, a.LiveInDayRate, a.KycStatus, a.Gstin != null)).Take(50).ToListAsync(ct);
    }

    public async Task<ElderDto> AddElderAsync(ElderRequest req, CancellationToken ct)
    {
        var family = await _access.RequireFamilyAsync(ct);
        if (!req.ConsentHealth) throw new AppException("Health-data consent is required.");
        LookupService.RequireAdult(req.Age);
        var elder = new Elder
        {
            FamilyId = family.Id,
            FullName = req.FullName.Trim(),
            Age = req.Age,
            Gender = string.IsNullOrWhiteSpace(req.Gender) ? null : req.Gender.Trim(),
            Address = req.Address.Trim(),
            City = req.City.Trim(),
            Conditions = req.Conditions,
            Allergies = req.Allergies,
            EmergencyContact = req.EmergencyContact,
            ConsentHealth = req.ConsentHealth,
            ConsentPhotos = req.ConsentPhotos
        };
        _db.Elders.Add(elder);
        await _db.SaveChangesAsync(ct);
        await _access.AuditAsync("elder.create", elder.Id, ct);
        return CareAccess.MapElder(elder);
    }

    public async Task<List<ElderDto>> MyEldersAsync(CancellationToken ct)
    {
        var family = await _access.RequireFamilyAsync(ct);
        return await _db.Elders.Where(e => e.FamilyId == family.Id).Select(e => CareAccess.MapElder(e)).ToListAsync(ct);
    }

    public async Task<CareRequestDto> CreateRequestAsync(CreateCareRequest req, CancellationToken ct)
    {
        var family = await _access.RequireFamilyAsync(ct);
        var elder = await _db.Elders.FirstOrDefaultAsync(e => e.Id == req.ElderId && e.FamilyId == family.Id, ct)
            ?? throw new AppException("Elder not found.", 404);
        if (req.EndAt <= req.StartAt) throw new AppException("End must be after start.");

        if (req.InstantBook)
        {
            if (req.CaregiverId is not int cid) throw new AppException("Choose a caregiver to instant-book.");
            var cg = await _db.Caregivers.Include(c => c.User).Include(c => c.Documents).FirstOrDefaultAsync(c => c.Id == cid && c.KycStatus == KycStatus.Passed, ct)
                ?? throw new AppException("Caregiver is not available.");
            if (!cg.User.IsActive) throw new AppException("That account is disabled.", 403);
            KycService.RequireAssignReady(cg, await _db.ReviewerChecks.Where(x => x.SubjectKind == ReviewerSubjects.Caregiver && x.SubjectId == cg.Id).ToListAsync(ct));
            if (await _access.OverlapsAsync(cid, req.StartAt, req.EndAt, ct))
                throw new AppException("That slot is not free.");
            var episode = await _access.EnsureEpisodeAsync(elder.Id, null, ct);
            await _access.AssignAndShiftAsync(episode.Id, cid, req.StartAt, req.EndAt, ct);
            var booked = new CareRequest
            {
                ElderId = elder.Id, CaregiverId = cid, Mode = req.Mode, StartAt = req.StartAt, EndAt = req.EndAt,
                Notes = req.Notes, Preferences = req.Preferences, Status = RequestStatus.Booked, InstantBook = true
            };
            _db.CareRequests.Add(booked);
            await _db.SaveChangesAsync(ct);
            return CareAccess.MapRequest(booked, elder.FullName);
        }

        if (req.AgencyId is int agencyId)
        {
            var agency = await _db.Agencies.FirstOrDefaultAsync(a => a.Id == agencyId && a.KycStatus == KycStatus.Passed && !a.Suspended, ct)
                ?? throw new AppException("Agency is not available.");
        }
        var row = new CareRequest
        {
            ElderId = elder.Id, CaregiverId = req.CaregiverId, AgencyId = req.AgencyId, Mode = req.Mode,
            StartAt = req.StartAt, EndAt = req.EndAt, Notes = req.Notes, Preferences = req.Preferences,
            Status = RequestStatus.Open, InstantBook = false
        };
        _db.CareRequests.Add(row);
        await _db.SaveChangesAsync(ct);
        return CareAccess.MapRequest(row, elder.FullName);
    }

    public async Task<List<CareRequestDto>> InboxAsync(CancellationToken ct)
    {
        if (_access.Current.Role == AppRoles.Caregiver)
        {
            var cg = await _access.RequireCaregiverAsync(ct);
            if (cg.AgencyId is not null) return await AgencyInboxAsync(ct);
            return await _db.CareRequests.Include(r => r.Elder)
                .Where(r => r.CaregiverId == cg.Id || (r.CaregiverId == null && r.AgencyId == null && r.Status == RequestStatus.Open))
                .OrderByDescending(r => r.Id).Take(50)
                .Select(r => CareAccess.MapRequest(r, r.Elder.FullName)).ToListAsync(ct);
        }
        if (_access.Current.Role == AppRoles.AgencyAdmin)
            return await AgencyInboxAsync(ct);
        var family = await _access.RequireFamilyAsync(ct);
        return await _db.CareRequests.Include(r => r.Elder)
            .Where(r => r.Elder.FamilyId == family.Id)
            .OrderByDescending(r => r.Id).Take(50)
            .Select(r => CareAccess.MapRequest(r, r.Elder.FullName)).ToListAsync(ct);
    }

    private async Task<List<CareRequestDto>> AgencyInboxAsync(CancellationToken ct)
    {
        var agency = await _access.RequireAgencyAsync(ct);
        return await _db.CareRequests.Include(r => r.Elder)
            .Where(r => r.AgencyId == agency.Id || (r.AgencyId == null && r.CaregiverId == null && r.Status == RequestStatus.Open))
            .OrderByDescending(r => r.Id).Take(50)
            .Select(r => CareAccess.MapRequest(r, r.Elder.FullName)).ToListAsync(ct);
    }

    public async Task RespondRequestAsync(int id, bool accept, int? staffCaregiverId, CancellationToken ct)
    {
        var req = await _db.CareRequests.Include(r => r.Elder).FirstOrDefaultAsync(r => r.Id == id, ct)
            ?? throw new AppException("Request not found.", 404);
        if (req.Status != RequestStatus.Open) throw new AppException("Request is no longer open.");
        if (!accept)
        {
            req.Status = RequestStatus.Declined;
            await _db.SaveChangesAsync(ct);
            return;
        }
        int caregiverId;
        int? agencyId = null;
        if (_access.Current.Role == AppRoles.AgencyAdmin)
        {
            var agency = await _access.RequireAgencyAsync(ct);
            agencyId = agency.Id;
            caregiverId = staffCaregiverId ?? throw new AppException("Assign a staff caregiver.");
            var staff = await _db.Caregivers.Include(c => c.User).Include(c => c.Documents).FirstOrDefaultAsync(c => c.Id == caregiverId && c.AgencyId == agency.Id, ct)
                ?? throw new AppException("Staff not found.");
            KycService.RequireAssignReady(staff, await _db.ReviewerChecks.Where(x => x.SubjectKind == ReviewerSubjects.Caregiver && x.SubjectId == staff.Id).ToListAsync(ct));
        }
        else
        {
            var cg = await _access.RequireCaregiverAsync(ct);
            var ready = await _db.Caregivers.Include(c => c.User).Include(c => c.Documents).FirstAsync(c => c.Id == cg.Id, ct);
            KycService.RequireAssignReady(ready, await _db.ReviewerChecks.Where(x => x.SubjectKind == ReviewerSubjects.Caregiver && x.SubjectId == ready.Id).ToListAsync(ct));
            caregiverId = cg.Id;
        }
        if (await _access.OverlapsAsync(caregiverId, req.StartAt, req.EndAt, ct))
            throw new AppException("That slot overlaps another shift.");
        var episode = await _access.EnsureEpisodeAsync(req.ElderId, agencyId, ct);
        await _access.AssignAndShiftAsync(episode.Id, caregiverId, req.StartAt, req.EndAt, ct);
        req.Status = RequestStatus.Accepted;
        req.CaregiverId = caregiverId;
        req.AgencyId = agencyId;
        await _db.SaveChangesAsync(ct);
    }

    public async Task<List<EpisodeDto>> EpisodesAsync(CancellationToken ct)
    {
        IQueryable<CareEpisode> q = _db.Episodes.Include(e => e.Elder);
        if (_access.Current.Role == AppRoles.Family)
        {
            var family = await _access.RequireFamilyAsync(ct);
            q = q.Where(e => e.Elder.FamilyId == family.Id);
        }
        else if (_access.Current.Role == AppRoles.Caregiver)
        {
            var cg = await _access.RequireCaregiverAsync(ct);
            q = q.Where(e => _db.Assignments.Any(a => a.EpisodeId == e.Id && a.CaregiverId == cg.Id && a.Active));
        }
        else if (_access.Current.Role == AppRoles.HospitalCoordinator)
        {
            var h = await _access.RequireHospitalAsync(ct);
            q = q.Where(e => e.HospitalOrgId == h.HospitalOrgId);
        }
        else if (_access.Current.Role == AppRoles.AgencyAdmin)
        {
            var agency = await _access.RequireAgencyAsync(ct);
            q = q.Where(e => e.AgencyId == agency.Id);
        }
        else _access.RequireAdmin();
        return await q.OrderByDescending(e => e.Id).Take(50)
            .Select(e => new EpisodeDto(e.Id, e.ElderId, e.Elder.FullName, e.AgencyId, e.PlanTemplate, e.PlanNotes, e.Active, e.StartDate))
            .ToListAsync(ct);
    }

    public async Task<EpisodeDto> GetEpisodeAsync(int id, CancellationToken ct)
    {
        await _access.EnsureEpisodeAccessAsync(id, ct);
        var e = await _db.Episodes.Include(x => x.Elder).FirstAsync(x => x.Id == id, ct);
        await _access.AuditAsync("episode.open", e.ElderId, ct);
        return new EpisodeDto(e.Id, e.ElderId, e.Elder.FullName, e.AgencyId, e.PlanTemplate, e.PlanNotes, e.Active, e.StartDate);
    }

    public async Task UpdatePlanAsync(int episodeId, UpdatePlanRequest req, CancellationToken ct)
    {
        var e = await _access.EnsureEpisodeAccessAsync(episodeId, ct);
        if (_access.Current.Role is not (AppRoles.AgencyAdmin or AppRoles.Caregiver or AppRoles.HospitalCoordinator))
            throw new AppException("Only the care team can edit the plan.", 403);
        if (_access.Current.Role == AppRoles.Caregiver)
        {
            var writer = await _access.RequireCaregiverAsync(ct);
            if (CareKinds.IsSupport(writer.Kind))
                throw new AppException("Attendants and ayahs cannot edit the care plan.", 403);
        }
        e.PlanTemplate = string.IsNullOrWhiteSpace(req.PlanTemplate) ? "general" : req.PlanTemplate.Trim();
        e.PlanNotes = req.PlanNotes;
        await _db.SaveChangesAsync(ct);
    }

    public async Task<List<ShiftDto>> ShiftsAsync(int? episodeId, CancellationToken ct)
    {
        var q = _db.Shifts.Include(s => s.Visit).Include(s => s.Caregiver).ThenInclude(c => c.User).Include(s => s.Episode).ThenInclude(e => e.Elder).AsQueryable();
        if (episodeId is int eid)
        {
            await _access.EnsureEpisodeAccessAsync(eid, ct);
            q = q.Where(s => s.EpisodeId == eid);
        }
        else if (_access.Current.Role == AppRoles.Caregiver)
        {
            var cg = await _access.RequireCaregiverAsync(ct);
            q = q.Where(s => s.CaregiverId == cg.Id);
        }
        else if (_access.Current.Role == AppRoles.Family)
        {
            var family = await _access.RequireFamilyAsync(ct);
            q = q.Where(s => s.Episode.Elder.FamilyId == family.Id);
        }
        else if (_access.Current.Role == AppRoles.AgencyAdmin)
        {
            var agency = await _access.RequireAgencyAsync(ct);
            q = q.Where(s => s.Caregiver.AgencyId == agency.Id || s.Episode.AgencyId == agency.Id);
        }
        return await q.OrderBy(s => s.SlotStart).Take(100)
            .Select(s => new ShiftDto(
                s.Id,
                s.EpisodeId,
                s.CaregiverId,
                s.Caregiver.User.FullName,
                s.SlotStart,
                s.SlotEnd,
                s.Status,
                s.ReplacementRequestedAt,
                s.Visit != null ? s.Visit.Status : null,
                s.Visit != null ? s.Visit.CheckInAt : null,
                s.Visit != null ? s.Visit.CheckOutAt : null,
                s.Visit != null ? s.Visit.HandoverNote : null))
            .ToListAsync(ct);
    }

    public async Task CheckInAsync(int shiftId, string? note, CancellationToken ct)
    {
        var cg = await _access.RequireCaregiverAsync(ct);
        var strategy = _db.Database.CreateExecutionStrategy();
        await strategy.ExecuteAsync(async () =>
        {
            await using var tx = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
            var shift = await _db.Shifts.Include(s => s.Visit).FirstOrDefaultAsync(s => s.Id == shiftId && s.CaregiverId == cg.Id, ct)
                ?? throw new AppException("Shift not found.", 404);
            if (shift.Visit?.Status == VisitStatus.CheckedIn)
            {
                await tx.CommitAsync(ct);
                return;
            }
            if (await _db.Visits.AnyAsync(v => v.Shift.CaregiverId == cg.Id && v.Status == VisitStatus.CheckedIn, ct))
                throw new AppException("Finish the open visit before checking in again.");
            var visit = shift.Visit ?? new Visit { ShiftId = shift.Id, Status = VisitStatus.Scheduled };
            if (shift.Visit is null) _db.Visits.Add(visit);
            visit.Status = VisitStatus.CheckedIn;
            visit.CheckInAt = DateTime.UtcNow;
            visit.Note = note;
            await _db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);
        });
    }

    public async Task CheckOutAsync(int shiftId, string? note, CancellationToken ct)
    {
        var cg = await _access.RequireCaregiverAsync(ct);
        var shift = await _db.Shifts.Include(s => s.Visit).FirstOrDefaultAsync(s => s.Id == shiftId && s.CaregiverId == cg.Id, ct)
            ?? throw new AppException("Shift not found.", 404);
        if (shift.Visit is null || shift.Visit.Status != VisitStatus.CheckedIn)
            throw new AppException("Check in first.");
        if (string.IsNullOrWhiteSpace(note))
            throw new AppException("Write a handover note before check-out.");
        shift.Visit.Status = VisitStatus.CheckedOut;
        shift.Visit.CheckOutAt = DateTime.UtcNow;
        shift.Visit.Note = note.Trim();
        shift.Visit.HandoverNote = note.Trim();
        await _db.SaveChangesAsync(ct);
        await CloseAssignmentIfIdleAsync(shift.EpisodeId, shift.CaregiverId, ct);
        await _db.SaveChangesAsync(ct);
    }

    async Task CloseAssignmentIfIdleAsync(int episodeId, int caregiverId, CancellationToken ct)
    {
        var stillOpen = await _db.Shifts.AnyAsync(s => s.EpisodeId == episodeId && s.CaregiverId == caregiverId && s.Status == ShiftStatus.Planned
            && (s.Visit == null || s.Visit.Status == VisitStatus.Scheduled || s.Visit.Status == VisitStatus.CheckedIn), ct);
        if (stillOpen) return;
        var rows = await _db.Assignments.Where(a => a.EpisodeId == episodeId && a.CaregiverId == caregiverId && a.Active).ToListAsync(ct);
        foreach (var row in rows) row.Active = false;
    }

    public async Task MarkNoShowAsync(int shiftId, CancellationToken ct)
    {
        var shift = await _db.Shifts.Include(s => s.Episode).ThenInclude(e => e.Elder).Include(s => s.Visit)
            .FirstOrDefaultAsync(s => s.Id == shiftId, ct) ?? throw new AppException("Shift not found.", 404);
        await _access.EnsureEpisodeAccessAsync(shift.EpisodeId, ct);
        if (_access.Current.Role is not (AppRoles.Family or AppRoles.AgencyAdmin))
            throw new AppException("Family or agency can mark a no-show.", 403);
        var visit = shift.Visit ?? new Visit { ShiftId = shift.Id };
        if (shift.Visit is null) _db.Visits.Add(visit);
        visit.Status = VisitStatus.NoShow;
        shift.ReplacementRequestedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        await CloseAssignmentIfIdleAsync(shift.EpisodeId, shift.CaregiverId, ct);
        await _db.SaveChangesAsync(ct);
    }

    public async Task ReplaceShiftAsync(int shiftId, int newCaregiverId, CancellationToken ct)
    {
        var agency = await _access.RequireAgencyAsync(ct);
        var shift = await _db.Shifts.FirstOrDefaultAsync(s => s.Id == shiftId, ct) ?? throw new AppException("Shift not found.", 404);
        var staff = await _db.Caregivers.Include(c => c.User).Include(c => c.Documents).FirstOrDefaultAsync(c => c.Id == newCaregiverId && c.AgencyId == agency.Id, ct)
            ?? throw new AppException("Staff not found.");
        KycService.RequireAssignReady(staff, await _db.ReviewerChecks.Where(x => x.SubjectKind == ReviewerSubjects.Caregiver && x.SubjectId == staff.Id).ToListAsync(ct));
        if (await _access.OverlapsAsync(newCaregiverId, shift.SlotStart, shift.SlotEnd, ct))
            throw new AppException("Replacement overlaps another shift.");
        shift.Status = ShiftStatus.Replaced;
        shift.ReplacedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        await CloseAssignmentIfIdleAsync(shift.EpisodeId, shift.CaregiverId, ct);
        await _access.AssignAndShiftAsync(shift.EpisodeId, staff.Id, shift.SlotStart, shift.SlotEnd, ct);
        var episode = await _db.Episodes.Include(e => e.Elder).FirstAsync(e => e.Id == shift.EpisodeId, ct);
        _db.FamilyNotices.Add(new FamilyNotice
        {
            FamilyId = episode.Elder.FamilyId,
            Message = $"Shift replaced. {staff.User.FullName} is now assigned. Open the episode for the verified caregiver card."
        });
        await _db.SaveChangesAsync(ct);
    }

    public async Task BlockCalendarAsync(BlockCalendarRequest req, CancellationToken ct)
    {
        var cg = await _access.RequireCaregiverAsync(ct);
        _db.CalendarBlocks.Add(new CalendarBlock { CaregiverId = cg.Id, StartAt = req.StartAt, EndAt = req.EndAt });
        await _db.SaveChangesAsync(ct);
    }

    public async Task<List<CalendarBlockDto>> CalendarBlocksAsync(CancellationToken ct)
    {
        var cg = await _access.RequireCaregiverAsync(ct);
        return await _db.CalendarBlocks.Where(b => b.CaregiverId == cg.Id).OrderByDescending(b => b.StartAt)
            .Select(b => new CalendarBlockDto(b.Id, b.StartAt, b.EndAt)).ToListAsync(ct);
    }

    public async Task SaveLogAsync(int episodeId, SaveCareLogRequest req, CancellationToken ct)
    {
        if (req.ComfortScore is < 1 or > 10) throw new AppException("Comfort score must be 1 to 10.");
        await _access.EnsureEpisodeAccessAsync(episodeId, ct);
        _db.CareLogs.Add(new CareLog
        {
            EpisodeId = episodeId,
            LogDate = IndiaTime.Today,
            ComfortScore = req.ComfortScore,
            Meals = req.Meals,
            Mobility = req.Mobility,
            Note = req.Note is { Length: > 200 } ? req.Note[..200] : req.Note,
            AuthorUserId = _access.RequireUser(),
            RecordedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync(ct);
    }

    public async Task<List<CareLogDto>> LogsAsync(int episodeId, CancellationToken ct)
    {
        await _access.EnsureEpisodeAccessAsync(episodeId, ct);
        var from = IndiaTime.Today.AddDays(-14);
        return await _db.CareLogs.Where(l => l.EpisodeId == episodeId && l.LogDate >= from)
            .OrderByDescending(l => l.LogDate)
            .Select(l => new CareLogDto(l.Id, l.LogDate, l.ComfortScore, l.Meals, l.Mobility, l.Note, l.RecordedAt, l.AuthorUserId))
            .ToListAsync(ct);
    }

    async Task RequireClinicalWriterAsync(CancellationToken ct)
    {
        if (_access.Current.Role != AppRoles.Caregiver)
            throw new AppException("Only the assigned nurse or physio can record this.", 403);
        var cg = await _access.RequireCaregiverAsync(ct);
        if (CareKinds.IsSupport(cg.Kind))
            throw new AppException("Attendants and ayahs cannot record vitals, wound notes, or incidents.", 403);
    }

    public async Task<List<WoundNoteDto>> WoundNotesAsync(int episodeId, CancellationToken ct)
    {
        await _access.EnsureEpisodeAccessAsync(episodeId, ct);
        return await _db.WoundNotes.Where(w => w.EpisodeId == episodeId).OrderByDescending(w => w.At)
            .Select(w => new WoundNoteDto(w.Id, w.Note, w.AuthorUserId, w.At)).ToListAsync(ct);
    }

    public async Task AddWoundNoteAsync(int episodeId, string note, CancellationToken ct)
    {
        var e = await _access.EnsureEpisodeAccessAsync(episodeId, ct);
        await RequireClinicalWriterAsync(ct);
        if (string.IsNullOrWhiteSpace(note)) throw new AppException("Write the wound note.");
        _db.WoundNotes.Add(new WoundNote { EpisodeId = episodeId, Note = note.Trim(), AuthorUserId = _access.RequireUser() });
        await _db.SaveChangesAsync(ct);
        await _access.AuditAsync("wound.note", e.ElderId, ct);
    }

    public async Task<HospitalPacketDto?> PacketAsync(int episodeId, CancellationToken ct)
    {
        var e = await _access.EnsureEpisodeAccessAsync(episodeId, ct);
        await _access.AuditAsync("packet.view", e.ElderId, ct);
        var p = e.HospitalPacket;
        return p is null ? null : new HospitalPacketDto(p.Diagnosis, p.Meds, p.FollowUpOn, p.DoctorName, p.DoctorRegNo, p.RedFlagNotes, p.DischargeFileKey != null);
    }

    public async Task SaveDischargeFileAsync(int elderId, Stream content, CancellationToken ct)
    {
        var h = await _access.RequireHospitalAsync(ct);
        var episode = await _db.Episodes.Include(x => x.HospitalPacket).FirstOrDefaultAsync(x => x.ElderId == elderId && x.HospitalOrgId == h.HospitalOrgId && x.Active, ct)
            ?? throw new AppException("Save the discharge packet first.");
        if (episode.HospitalPacket is null) throw new AppException("Save the discharge packet first.");
        var (key, type) = await _photos.SaveAsync(content, ct, allowPdf: true);
        episode.HospitalPacket.DischargeFileKey = key;
        episode.HospitalPacket.DischargeContentType = type;
        await _db.SaveChangesAsync(ct);
        await _access.AuditAsync("packet.file", elderId, ct);
    }

    public async Task<(Stream Content, string ContentType)> OpenDischargeFileAsync(int episodeId, CancellationToken ct)
    {
        var e = await _access.EnsureEpisodeAccessAsync(episodeId, ct);
        if (e.HospitalPacket?.DischargeFileKey is null) throw new AppException("No discharge file.", 404);
        await _access.AuditAsync("packet.download", e.ElderId, ct);
        return await _photos.OpenAsync(e.HospitalPacket.DischargeFileKey, ct) ?? throw new AppException("File missing.", 404);
    }

    public async Task<List<FamilyNoticeDto>> FamilyNoticesAsync(CancellationToken ct)
    {
        var family = await _access.RequireFamilyAsync(ct);
        return await _db.FamilyNotices.Where(n => n.FamilyId == family.Id).OrderByDescending(n => n.At).Take(30)
            .Select(n => new FamilyNoticeDto(n.Id, n.Message, n.At)).ToListAsync(ct);
    }

    public async Task MarkMarTakenAsync(int marId, CancellationToken ct)
    {
        var elder = await _access.MyElderAsync(ct);
        var row = await _db.MarLines.Include(m => m.Episode).FirstOrDefaultAsync(m => m.Id == marId && m.Episode.ElderId == elder.Id, ct)
            ?? throw new AppException("Medicine not found.", 404);
        row.TakenByElder = true;
        await _db.SaveChangesAsync(ct);
    }

    public async Task SaveVitalAsync(int episodeId, SaveVitalRequest req, CancellationToken ct)
    {
        var e = await _access.EnsureEpisodeAccessAsync(episodeId, ct);
        await RequireClinicalWriterAsync(ct);
        _db.VitalLogs.Add(new VitalLog
        {
            EpisodeId = episodeId,
            LogDate = IndiaTime.Today,
            Systolic = req.Systolic,
            Diastolic = req.Diastolic,
            Pulse = req.Pulse,
            TempC = req.TempC,
            Sugar = req.Sugar,
            AuthorUserId = _access.RequireUser(),
            RecordedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync(ct);
        await _access.AuditAsync("vitals.save", e.ElderId, ct);
    }

    public async Task<List<VitalDto>> VitalsAsync(int episodeId, CancellationToken ct)
    {
        await _access.EnsureEpisodeAccessAsync(episodeId, ct);
        return await _db.VitalLogs.Where(v => v.EpisodeId == episodeId).OrderByDescending(v => v.LogDate).Take(30)
            .Select(v => new VitalDto(v.Id, v.LogDate, v.Systolic, v.Diastolic, v.Pulse, v.TempC, v.Sugar, v.RecordedAt, v.AuthorUserId)).ToListAsync(ct);
    }

    public async Task AddAdlAsync(int episodeId, string activity, CancellationToken ct)
    {
        await _access.EnsureEpisodeAccessAsync(episodeId, ct);
        _db.AdlEntries.Add(new AdlEntry { EpisodeId = episodeId, At = DateTime.UtcNow, Activity = activity.Trim() });
        await _db.SaveChangesAsync(ct);
    }

    public async Task<List<AdlDto>> AdlAsync(int episodeId, CancellationToken ct)
    {
        await _access.EnsureEpisodeAccessAsync(episodeId, ct);
        return await _db.AdlEntries.Where(a => a.EpisodeId == episodeId).OrderByDescending(a => a.At).Take(50)
            .Select(a => new AdlDto(a.Id, a.At, a.Activity)).ToListAsync(ct);
    }

    public async Task AddMarAsync(int episodeId, AddMarRequest req, CancellationToken ct)
    {
        await _access.EnsureEpisodeAccessAsync(episodeId, ct);
        var cg = await _db.Caregivers.FirstOrDefaultAsync(c => c.UserId == _access.RequireUser(), ct)
            ?? throw new AppException("Only a KYC-passed nurse may record medicines.");
        if (cg.Kind != CaregiverKind.Nurse || cg.KycStatus != KycStatus.Passed)
            throw new AppException("Only a KYC-passed nurse may record medicines.");
        if (string.IsNullOrWhiteSpace(cg.CouncilName) || string.IsNullOrWhiteSpace(cg.CouncilNumber))
            throw new AppException("State nursing council name and RN/RM number are required before recording medicines.");
        if (string.IsNullOrWhiteSpace(req.Drug) || string.IsNullOrWhiteSpace(req.Dose))
            throw new AppException("Enter the medicine and dose from the existing chart. Nurses record what was given. They do not prescribe.");
        _db.MarLines.Add(new MarLine
        {
            EpisodeId = episodeId, Drug = req.Drug.Trim(), Dose = req.Dose.Trim(),
            ScheduledAt = req.ScheduledAt, Status = req.Status, WitnessName = req.WitnessName,
            AuthorUserId = cg.UserId, RecordedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync(ct);
    }

    public async Task<List<MarDto>> MarAsync(int episodeId, CancellationToken ct)
    {
        await _access.EnsureEpisodeAccessAsync(episodeId, ct);
        return await _db.MarLines.Where(m => m.EpisodeId == episodeId).OrderByDescending(m => m.ScheduledAt).Take(50)
            .Select(m => new MarDto(m.Id, m.Drug, m.Dose, m.ScheduledAt, m.Status, m.WitnessName, m.RecordedAt, m.TakenByElder)).ToListAsync(ct);
    }

    public async Task AddIncidentAsync(int episodeId, AddIncidentRequest req, CancellationToken ct)
    {
        var e = await _access.EnsureEpisodeAccessAsync(episodeId, ct);
        await RequireClinicalWriterAsync(ct);
        _db.Incidents.Add(new Incident { EpisodeId = episodeId, Kind = req.Kind, Note = req.Note.Trim(), FamilyNotified = true, AuthorUserId = _access.RequireUser() });
        await _db.SaveChangesAsync(ct);
        await _access.AuditAsync("incident", e.ElderId, ct);
    }

    public async Task<List<IncidentDto>> IncidentsAsync(int episodeId, CancellationToken ct)
    {
        await _access.EnsureEpisodeAccessAsync(episodeId, ct);
        return await _db.Incidents.Where(i => i.EpisodeId == episodeId).OrderByDescending(i => i.At)
            .Select(i => new IncidentDto(i.Id, i.Kind, i.Note, i.At, i.AuthorUserId)).ToListAsync(ct);
    }

    public async Task SosAsync(int elderId, bool ok, CancellationToken ct)
    {
        if (_access.Current.Role == AppRoles.Family)
        {
            var family = await _access.RequireFamilyAsync(ct);
            if (!await _db.Elders.AnyAsync(e => e.Id == elderId && e.FamilyId == family.Id, ct))
                throw new AppException("Elder not found.", 404);
        }
        else if (_access.Current.Role == AppRoles.Elder)
        {
            var mine = await _access.MyElderAsync(ct);
            if (mine.Id != elderId) throw new AppException("Elder not found.", 404);
        }
        else throw new AppException("SOS is for family or the elder.", 403);
        var userId = _access.RequireUser();
        var since = DateTime.UtcNow.AddMinutes(-1);
        if (await _db.AuditEvents.AnyAsync(a => a.UserId == userId && (a.Action == "sos.raise" || a.Action == "sos.ok") && a.At >= since, ct))
            throw new AppException("Wait a minute before sending SOS again.", 429);
        _db.SosEvents.Add(new SosEvent { ElderId = elderId, Ok = ok });
        await _db.SaveChangesAsync(ct);
        await _access.AuditAsync(ok ? "sos.ok" : "sos.raise", elderId, ct);
    }

    public async Task<List<SosEventDto>> DeskSosAsync(CancellationToken ct)
    {
        IQueryable<SosEvent> q = _db.SosEvents.Include(s => s.Elder);
        if (_access.Current.Role == AppRoles.AgencyAdmin)
        {
            var agency = await _access.RequireAgencyAsync(ct);
            q = q.Where(s => _db.Episodes.Any(e => e.ElderId == s.ElderId && e.AgencyId == agency.Id));
        }
        else if (_access.Current.Role == AppRoles.HospitalCoordinator)
        {
            var h = await _access.RequireHospitalAsync(ct);
            q = q.Where(s => _db.HospitalElderShares.Any(x => x.ElderId == s.ElderId && x.HospitalOrgId == h.HospitalOrgId)
                || _db.Episodes.Any(e => e.ElderId == s.ElderId && e.HospitalOrgId == h.HospitalOrgId));
        }
        else throw new AppException("Agency or hospital desk only.", 403);
        return await q.OrderByDescending(s => s.At).Take(50)
            .Select(s => new SosEventDto(s.Id, s.ElderId, s.Elder.FullName, s.Ok, s.At, "not shared"))
            .ToListAsync(ct);
    }

    public async Task<List<IncidentDto>> DeskIncidentsAsync(CancellationToken ct)
    {
        IQueryable<Incident> q = _db.Incidents.Include(i => i.Episode).ThenInclude(e => e.Elder);
        if (_access.Current.Role == AppRoles.AgencyAdmin)
        {
            var agency = await _access.RequireAgencyAsync(ct);
            q = q.Where(i => i.Episode.AgencyId == agency.Id);
        }
        else if (_access.Current.Role == AppRoles.HospitalCoordinator)
        {
            var h = await _access.RequireHospitalAsync(ct);
            q = q.Where(i => i.Episode.HospitalOrgId == h.HospitalOrgId);
        }
        else throw new AppException("Agency or hospital desk only.", 403);
        return await q.OrderByDescending(i => i.At).Take(50)
            .Select(i => new IncidentDto(i.Id, i.Kind, i.Note, i.At, i.AuthorUserId))
            .ToListAsync(ct);
    }

    public async Task<ElderDto> SetElderConsentAsync(int elderId, ConsentRequest req, CancellationToken ct)
    {
        var family = await _access.RequireFamilyAsync(ct);
        var elder = await _db.Elders.FirstOrDefaultAsync(e => e.Id == elderId && e.FamilyId == family.Id, ct)
            ?? throw new AppException("Elder not found.", 404);
        elder.ConsentHealth = req.ConsentHealth;
        elder.ConsentPhotos = req.ConsentPhotos;
        await _db.SaveChangesAsync(ct);
        await _access.AuditAsync(req.ConsentHealth ? "consent.health" : "consent.health.withdraw", elder.Id, ct);
        return CareAccess.MapElder(elder);
    }

    public async Task<List<CaregiverCardDto>> EpisodeCaregiversAsync(int episodeId, CancellationToken ct)
    {
        await _access.EnsureEpisodeAccessAsync(episodeId, ct);
        var ids = await _db.Assignments.Where(a => a.EpisodeId == episodeId && a.Active).Select(a => a.CaregiverId).Distinct().ToListAsync(ct);
        var rows = await _db.Caregivers.Include(c => c.User).Include(c => c.Agency).Include(c => c.Documents)
            .Where(c => ids.Contains(c.Id)).ToListAsync(ct);
        var checks = await _db.ReviewerChecks.Where(c => c.SubjectKind == ReviewerSubjects.Caregiver && ids.Contains(c.SubjectId) && c.CheckKind == ReviewerCheckKinds.Police && c.Matched)
            .Select(c => c.SubjectId).ToListAsync(ct);
        return rows.Select(c =>
        {
            var photo = c.Documents.FirstOrDefault(d => d.Kind == "Selfie") ?? c.Documents.FirstOrDefault(d => d.Kind == "Id" || d.Kind == "Aadhaar");
            var training = c.Kind == CaregiverKind.Nurse || c.Kind == CaregiverKind.Physio
                ? (string.IsNullOrWhiteSpace(c.CouncilNumber) ? "Council number not on file" : "Council on file")
                : "Training reviewed with KYC";
            return new CaregiverCardDto(c.Id, c.User.FullName, (int)c.Kind, c.Agency?.Name, c.CouncilName, c.CouncilNumber, training,
                c.Documents.Any(d => d.Kind == "Police"), checks.Contains(c.Id), photo?.Id);
        }).ToList();
    }

    public async Task<(Stream Content, string ContentType)> OpenCaregiverPhotoAsync(int episodeId, int caregiverId, CancellationToken ct)
    {
        await _access.EnsureEpisodeAccessAsync(episodeId, ct);
        var assigned = await _db.Assignments.AnyAsync(a => a.EpisodeId == episodeId && a.CaregiverId == caregiverId && a.Active, ct);
        if (!assigned) throw new AppException("Caregiver not found.", 404);
        var doc = await _db.KycDocuments.Where(d => d.CaregiverId == caregiverId && (d.Kind == "Selfie" || d.Kind == "Id" || d.Kind == "Aadhaar") && d.BlobKey != null)
            .OrderBy(d => d.Kind == "Selfie" ? 0 : 1).FirstOrDefaultAsync(ct)
            ?? throw new AppException("No photo on file.", 404);
        var opened = await _photos.OpenAsync(doc.BlobKey!, ct) ?? throw new AppException("Photo missing.", 404);
        return opened;
    }

    public async Task<List<SosEventDto>> FamilySosAsync(CancellationToken ct)
    {
        var family = await _access.RequireFamilyAsync(ct);
        return await _db.SosEvents.Where(s => s.Elder.FamilyId == family.Id)
            .OrderByDescending(s => s.At).Take(50)
            .Select(s => new SosEventDto(s.Id, s.ElderId, s.Elder.FullName, s.Ok, s.At, "not shared"))
            .ToListAsync(ct);
    }

    public async Task<ElderMeDto> MyElderHomeAsync(CancellationToken ct)
    {
        var elder = await _access.MyElderAsync(ct);
        var sos = await _db.SosEvents.Where(s => s.ElderId == elder.Id)
            .OrderByDescending(s => s.At).Take(20)
            .Select(s => new SosEventDto(s.Id, s.ElderId, elder.FullName, s.Ok, s.At, "not shared"))
            .ToListAsync(ct);
        var episodeId = await _db.Episodes.Where(e => e.ElderId == elder.Id && e.Active).OrderByDescending(e => e.Id).Select(e => (int?)e.Id).FirstOrDefaultAsync(ct);
        return new ElderMeDto(elder, sos, episodeId);
    }

    public async Task RateAsync(int episodeId, RateRequest req, CancellationToken ct)
    {
        var e = await _db.Episodes.Include(x => x.Elder).FirstOrDefaultAsync(x => x.Id == episodeId, ct)
            ?? throw new AppException("Episode not found.", 404);
        if (_access.Current.Role == AppRoles.Family)
        {
            var family = await _access.RequireFamilyAsync(ct);
            if (e.Elder.FamilyId != family.Id) throw new AppException("Episode not found.", 404);
        }
        else if (_access.Current.Role == AppRoles.Elder)
        {
            var elder = await _access.MyElderAsync(ct);
            if (e.ElderId != elder.Id) throw new AppException("Episode not found.", 404);
        }
        else throw new AppException("Family or elder login required.", 403);
        if (e.StartDate.Date > IndiaTime.Today)
            throw new AppException("Rate after care has started.");
        if (req.Stars is < 1 or > 5) throw new AppException("Stars must be 1 to 5.");
        var userId = _access.RequireUser();
        var existing = await _db.Ratings.FirstOrDefaultAsync(r => r.EpisodeId == episodeId && r.RaterUserId == userId, ct);
        if (existing is not null)
        {
            existing.Stars = req.Stars;
            existing.Comment = req.Comment;
            existing.At = DateTime.UtcNow;
        }
        else
            _db.Ratings.Add(new Rating { EpisodeId = episodeId, Stars = req.Stars, Comment = req.Comment, RaterUserId = userId, RaterRole = _access.Current.Role ?? AppRoles.Family });
        await _db.SaveChangesAsync(ct);
    }

    public async Task<WhatsAppOptOutDto> GetWhatsAppOptOutAsync(CancellationToken ct)
    {
        var user = await _users.FindByIdAsync(_access.RequireUser()) ?? throw new AppException("User not found.", 404);
        return new WhatsAppOptOutDto(user.WhatsAppOptOut);
    }

    public async Task<WhatsAppOptOutDto> OptOutWhatsAppAsync(bool optOut, CancellationToken ct)
    {
        var user = await _users.FindByIdAsync(_access.RequireUser()) ?? throw new AppException("User not found.", 404);
        user.WhatsAppOptOut = optOut;
        await _users.UpdateAsync(user);
        return new WhatsAppOptOutDto(user.WhatsAppOptOut);
    }

    public async Task SubscribePushAsync(PushSubscribeRequest req, CancellationToken ct)
    {
        var userId = _access.RequireUser();
        var existing = await _db.PushSubscriptions.FirstOrDefaultAsync(p => p.UserId == userId && p.Endpoint == req.Endpoint, ct);
        if (existing is null)
            _db.PushSubscriptions.Add(new PushSubscription { UserId = userId, Endpoint = req.Endpoint, P256dh = req.P256dh, Auth = req.Auth });
        else
        {
            existing.P256dh = req.P256dh; existing.Auth = req.Auth;
        }
        await _db.SaveChangesAsync(ct);
    }

    public async Task AddBranchAsync(BranchRequest req, CancellationToken ct)
    {
        var agency = await _access.RequireAgencyAsync(ct);
        _db.Branches.Add(new Branch { AgencyId = agency.Id, Name = req.Name.Trim(), City = req.City.Trim() });
        await _db.SaveChangesAsync(ct);
    }

    public async Task<List<BranchDto>> BranchesAsync(CancellationToken ct)
    {
        var agency = await _access.RequireAgencyAsync(ct);
        return await _db.Branches.Where(b => b.AgencyId == agency.Id).Select(b => new BranchDto(b.Id, b.Name, b.City)).ToListAsync(ct);
    }

    public async Task<List<StaffDto>> StaffAsync(CancellationToken ct)
    {
        var agency = await _access.RequireAgencyAsync(ct);
        return await _db.Caregivers.Include(c => c.User).Where(c => c.AgencyId == agency.Id)
            .Select(c => new StaffDto(c.Id, c.User.FullName, c.Kind, c.KycStatus, c.Phone)).ToListAsync(ct);
    }

    public async Task<OccupancyDto> OccupancyAsync(CancellationToken ct)
    {
        var agency = await _access.RequireAgencyAsync(ct);
        var staffIds = await _db.Caregivers.Where(c => c.AgencyId == agency.Id).Select(c => c.Id).ToListAsync(ct);
        var shifts = await _db.Shifts.Where(s => staffIds.Contains(s.CaregiverId) && s.Status == ShiftStatus.Planned).ToListAsync(ct);
        var hours = (int)shifts.Sum(s => (s.SlotEnd - s.SlotStart).TotalHours);
        var billed = await _db.Invoices.Where(i => i.AgencyId == agency.Id && !i.IsCommission).SumAsync(i => (int?)i.HoursOrDays, ct) ?? 0;
        return new OccupancyDto(hours, billed);
    }

    public async Task AddConsumableAsync(ConsumableRequest req, CancellationToken ct)
    {
        var agency = await _access.RequireAgencyAsync(ct);
        _db.ConsumableIssues.Add(new ConsumableIssue { AgencyId = agency.Id, ElderId = req.ElderId, Item = req.Item.Trim(), Quantity = req.Quantity });
        await _db.SaveChangesAsync(ct);
    }

    public async Task<List<ConsumableDto>> ConsumablesAsync(CancellationToken ct)
    {
        var agency = await _access.RequireAgencyAsync(ct);
        return await _db.ConsumableIssues.Where(c => c.AgencyId == agency.Id).OrderByDescending(c => c.At)
            .Select(c => new ConsumableDto(c.Id, c.ElderId, c.Item, c.Quantity, c.At)).Take(50).ToListAsync(ct);
    }

    public async Task<PhotoDto> UploadEpisodePhotoAsync(int episodeId, Stream content, string contentType, string kind, CancellationToken ct)
    {
        var e = await _access.EnsureEpisodeAccessAsync(episodeId, ct);
        if (string.Equals(kind, "Wound", StringComparison.OrdinalIgnoreCase))
            await RequireClinicalWriterAsync(ct);
        if (!string.Equals(kind, "Wound", StringComparison.OrdinalIgnoreCase) && !string.Equals(kind, "Id", StringComparison.OrdinalIgnoreCase))
            throw new AppException("Kind must be Wound or Id.");
        if (!e.Elder.ConsentPhotos)
            throw new AppException("The family has not consented to photos.");
        var (key, storedType) = await _photos.SaveAsync(content, ct);
        var row = new CarePhoto { EpisodeId = episodeId, Kind = kind, BlobKey = key, ContentType = storedType };
        _db.CarePhotos.Add(row);
        await _db.SaveChangesAsync(ct);
        return new PhotoDto(row.Id, row.Kind, $"/api/v1/photos/{row.Id}", row.At);
    }

    public async Task<List<PhotoDto>> PhotosAsync(int episodeId, CancellationToken ct)
    {
        await _access.EnsureEpisodeAccessAsync(episodeId, ct);
        return await _db.CarePhotos.Where(p => p.EpisodeId == episodeId).OrderByDescending(p => p.At)
            .Select(p => new PhotoDto(p.Id, p.Kind, "/api/v1/photos/" + p.Id, p.At)).ToListAsync(ct);
    }

    public async Task<(Stream Content, string ContentType)> OpenPhotoAsync(int id, CancellationToken ct)
    {
        var row = await _db.CarePhotos.FirstOrDefaultAsync(p => p.Id == id, ct) ?? throw new AppException("Photo not found.", 404);
        await _access.EnsureEpisodeAccessAsync(row.EpisodeId, ct);
        var file = await _photos.OpenAsync(row.BlobKey, ct) ?? throw new AppException("Photo file is missing.", 404);
        return file;
    }

    public async Task<List<RatingDto>> RatingsAsync(int episodeId, CancellationToken ct)
    {
        await _access.EnsureEpisodeAccessAsync(episodeId, ct);
        return await _db.Ratings.Where(r => r.EpisodeId == episodeId)
            .OrderByDescending(r => r.At)
            .Select(r => new RatingDto(r.Stars, r.Comment, r.RaterRole, null, r.At)).ToListAsync(ct);
    }

    public async Task HospitalStartAsync(HospitalPacketRequest req, CancellationToken ct)
    {
        var h = await _access.RequireHospitalAsync(ct);
        var elder = await _db.Elders.FirstOrDefaultAsync(e => e.Id == req.ElderId, ct) ?? throw new AppException("Elder not found.", 404);
        var shared = await _db.HospitalElderShares.AnyAsync(s => s.HospitalOrgId == h.HospitalOrgId && s.ElderId == elder.Id, ct);
        if (!shared) throw new AppException("The family has not shared this elder with your hospital.");
        var episode = await _access.EnsureEpisodeAsync(elder.Id, req.AgencyId, ct);
        episode.HospitalOrgId = h.HospitalOrgId;
        if (string.IsNullOrWhiteSpace(req.DoctorName) || string.IsNullOrWhiteSpace(req.DoctorRegNo))
            throw new AppException("Doctor name and medical council registration number are required.");
        if (episode.HospitalPacket is null)
            _db.HospitalPackets.Add(new HospitalPacket { EpisodeId = episode.Id, Diagnosis = req.Diagnosis, Meds = req.Meds, FollowUpOn = req.FollowUpOn, DoctorName = req.DoctorName.Trim(), DoctorRegNo = req.DoctorRegNo.Trim(), RedFlagNotes = req.RedFlagNotes });
        else
        {
            episode.HospitalPacket.Diagnosis = req.Diagnosis;
            episode.HospitalPacket.Meds = req.Meds;
            episode.HospitalPacket.FollowUpOn = req.FollowUpOn;
            episode.HospitalPacket.DoctorName = req.DoctorName.Trim();
            episode.HospitalPacket.DoctorRegNo = req.DoctorRegNo.Trim();
            episode.HospitalPacket.RedFlagNotes = req.RedFlagNotes;
        }
        if (req.CaregiverId is int cid)
        {
            var staff = await _db.Caregivers.Include(c => c.User).Include(c => c.Documents).FirstOrDefaultAsync(c => c.Id == cid && c.HospitalOrgId == h.HospitalOrgId && c.KycStatus == KycStatus.Passed, ct)
                ?? throw new AppException("Choose a KYC-passed caregiver from this hospital.");
            KycService.RequireAssignReady(staff, await _db.ReviewerChecks.Where(x => x.SubjectKind == ReviewerSubjects.Caregiver && x.SubjectId == staff.Id).ToListAsync(ct));
            await _access.AssignAndShiftAsync(episode.Id, staff.Id, DateTime.UtcNow, DateTime.UtcNow.AddHours(12), ct);
        }
        await _db.SaveChangesAsync(ct);
    }

    public async Task<List<VisitDto>> HospitalVisitsAsync(CancellationToken ct)
    {
        var h = await _access.RequireHospitalAsync(ct);
        return await _db.Visits.Include(v => v.Shift).ThenInclude(s => s.Episode)
            .Where(v => v.Shift.Episode.HospitalOrgId == h.HospitalOrgId)
            .OrderByDescending(v => v.Id).Take(100)
            .Select(v => new VisitDto(v.Id, v.ShiftId, v.Status, v.CheckInAt, v.CheckOutAt, v.Note))
            .ToListAsync(ct);
    }

    public async Task ShareHospitalAsync(ShareHospitalRequest req, CancellationToken ct)
    {
        var family = await _access.RequireFamilyAsync(ct);
        var elder = await _db.Elders.FirstOrDefaultAsync(e => e.Id == req.ElderId && e.FamilyId == family.Id, ct)
            ?? throw new AppException("Elder not found.", 404);
        if (!elder.ConsentHealth) throw new AppException("Health-data consent is required before sharing.");
        var hospital = await _db.Hospitals.FirstOrDefaultAsync(h => h.Id == req.HospitalId && h.KycStatus == KycStatus.Passed, ct)
            ?? throw new AppException("Hospital is not verified yet.");
        if (await _db.HospitalElderShares.AnyAsync(s => s.ElderId == elder.Id && s.HospitalOrgId == hospital.Id, ct))
            return;
        _db.HospitalElderShares.Add(new HospitalElderShare { ElderId = elder.Id, HospitalOrgId = hospital.Id });
        await _db.SaveChangesAsync(ct);
        await _access.AuditAsync("hospital.share", elder.Id, ct);
    }

    public Task<List<HospitalPickDto>> PassedHospitalsAsync(CancellationToken ct) =>
        _db.Hospitals.AsNoTracking().Where(h => h.KycStatus == KycStatus.Passed)
            .OrderBy(h => h.Name)
            .Select(h => new HospitalPickDto(h.Id, h.Name, h.City, h.KycStatus))
            .ToListAsync(ct);
}
