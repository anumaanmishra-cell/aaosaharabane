using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SevaSetu.Application.Common;
using SevaSetu.Application.Dtos;

namespace SevaSetu.Application.Services;

public class KycService
{
    private readonly IKycStore _db;
    private readonly CareAccess _access;
    private readonly UserManager<ApplicationUser> _users;
    private readonly IPhotoStore _photos;
    private readonly IIdentityCheck _identity;
    private readonly LookupService _lookup;

    public KycService(IKycStore db, CareAccess access, UserManager<ApplicationUser> users, IPhotoStore photos, IIdentityCheck identity, LookupService lookup)
    {
        _db = db;
        _access = access;
        _users = users;
        _photos = photos;
        _identity = identity;
        _lookup = lookup;
    }

    public async Task SetKycAsync(int caregiverId, KycDecisionRequest req, CancellationToken ct)
    {
        _access.RequireKycDesk();
        var cg = await _db.Caregivers.Include(c => c.Documents).Include(c => c.Education).Include(c => c.Experience)
            .FirstOrDefaultAsync(c => c.Id == caregiverId, ct)
            ?? throw new AppException("Not found.", 404);
        if (req.Status is not (KycStatus.Passed or KycStatus.Failed))
            throw new AppException("Use Pass or Fail.");
        if (req.Status == KycStatus.Failed && string.IsNullOrWhiteSpace(req.Reason))
            throw new AppException("Write a reason when KYC fails.");
        if (req.Status == KycStatus.Passed)
            AssertPassCaregiver(cg, await LoadChecksAsync(ReviewerSubjects.Caregiver, cg.Id, ct));
        cg.KycStatus = req.Status;
        cg.KycReason = req.Status == KycStatus.Failed ? req.Reason!.Trim() : null;
        if (req.Status == KycStatus.Failed)
            await ClearChecksAsync(ReviewerSubjects.Caregiver, cg.Id, ct);
        await _db.SaveChangesAsync(ct);
        await _access.AuditAsync(req.Status == KycStatus.Passed ? "kyc.pass" : "kyc.fail", null, ct);
    }

    public async Task<List<AdminKycQueueDto>> KycQueueAsync(int skip, int take, CancellationToken ct)
    {
        _access.RequireKycDesk();
        take = Math.Clamp(take, 1, 100);
        skip = Math.Max(0, skip);
        return await _db.Caregivers.AsNoTracking()
            .Where(c => c.AgencyId == null && c.HospitalOrgId == null && c.KycStatus == KycStatus.Pending)
            .OrderBy(c => c.Id)
            .Skip(skip).Take(take)
            .Select(c => new AdminKycQueueDto(c.Id, c.User.FullName, c.Phone, c.City, c.Kind, c.Documents.Count()))
            .ToListAsync(ct);
    }

    public async Task<MyKycDto> MyKycAsync(CancellationToken ct)
    {
        var cg = await _access.RequireCaregiverAsync(ct);
        var docs = await _db.KycDocuments.Where(d => d.CaregiverId == cg.Id).OrderByDescending(d => d.Id)
            .Select(d => new KycDocDto(d.Id, d.Kind, d.Label, d.ContentType, false)).ToListAsync(ct);
        var education = await _db.CaregiverEducations.AsNoTracking().Where(e => e.CaregiverId == cg.Id)
            .OrderByDescending(e => e.Id)
            .Select(e => new EducationDto(e.Id, e.Qualification, e.Institute, e.YearCompleted, e.DocumentId, e.DetailsMatch))
            .ToListAsync(ct);
        var experience = await _db.CaregiverExperiences.AsNoTracking().Where(e => e.CaregiverId == cg.Id)
            .OrderByDescending(e => e.Id)
            .Select(e => new ExperienceDto(e.Id, e.Employer, e.RoleTitle, e.StartedOn, e.EndedOn, e.DocumentId, e.DetailsMatch))
            .ToListAsync(ct);
        return new MyKycDto(
            cg.Id, cg.KycStatus, cg.KycReason, cg.AgencyId != null || cg.HospitalOrgId != null, docs,
            cg.Kind, LookupService.DisplayAadhaar(cg.Aadhaar.Last4), cg.Aadhaar.VerifiedAt, cg.Aadhaar.Source, cg.Aadhaar.VerifiedName,
            cg.CouncilName, cg.CouncilNumber, cg.CouncilExpiry, cg.Nuid, education, experience,
            cg.IdKind, OfflineEkycDone(cg.Aadhaar), cg.IsFresher, cg.CouncilCompletedAt);
    }

    public async Task<AdminKycPackDto> AdminKycPackAsync(int caregiverId, CancellationToken ct)
    {
        _access.RequireKycDesk();
        var cg = await _db.Caregivers.Include(c => c.User).Include(c => c.Documents)
            .Include(c => c.Education).Include(c => c.Experience)
            .Include(c => c.Country).Include(c => c.State).Include(c => c.District)
            .Include(c => c.Agency).Include(c => c.Hospital)
            .FirstOrDefaultAsync(c => c.Id == caregiverId, ct)
            ?? throw new AppException("Not found.", 404);
        var docs = cg.Documents.OrderByDescending(d => d.Id).Select(d => new KycDocDto(d.Id, d.Kind, d.Label, d.ContentType, false)).ToList();
        return MapKycPack(cg, docs, await LoadCheckDtosAsync(ReviewerSubjects.Caregiver, cg.Id, ct));
    }

    public async Task<(Stream Content, string ContentType, string FileName)> OpenKycDocumentAsync(int id, CancellationToken ct)
    {
        var row = await _db.KycDocuments.Include(d => d.Caregiver).FirstOrDefaultAsync(d => d.Id == id, ct)
            ?? throw new AppException("Document not found.", 404);
        if (_access.Current.Role is AppRoles.PlatformAdmin or AppRoles.PlatformVerifier) { }
        else if (_access.Current.Role == AppRoles.AgencyAdmin)
        {
            var agency = await _access.RequireAgencyAsync(ct);
            if (row.Caregiver.AgencyId != agency.Id) throw new AppException("Document not found.", 404);
        }
        else if (_access.Current.Role == AppRoles.HospitalCoordinator)
        {
            var h = await _access.RequireHospitalAsync(ct);
            if (row.Caregiver.HospitalOrgId != h.HospitalOrgId) throw new AppException("Document not found.", 404);
        }
        else if (_access.Current.Role == AppRoles.Caregiver)
        {
            var cg = await _access.RequireCaregiverAsync(ct);
            if (row.CaregiverId != cg.Id) throw new AppException("Document not found.", 404);
        }
        else throw new AppException("Document not found.", 404);
        if (string.IsNullOrEmpty(row.BlobKey)) throw new AppException("Photo file is missing.", 404);
        var file = await _photos.OpenAsync(row.BlobKey, ct) ?? throw new AppException("Photo file is missing.", 404);
        _db.DataAccessLogs.Add(new DataAccessLog { UserId = _access.RequireUser(), Action = "kyc.doc.open", Detail = $"doc:{id}" });
        await _db.SaveChangesAsync(ct);
        var ext = file.ContentType switch
        {
            "image/png" => ".png",
            "image/webp" => ".webp",
            "application/pdf" => ".pdf",
            _ => ".jpg"
        };
        var label = string.IsNullOrWhiteSpace(row.Label) ? row.Kind : row.Label;
        var safe = string.Join("_", label.Split(Path.GetInvalidFileNameChars(), StringSplitOptions.RemoveEmptyEntries));
        return (file.Content, file.ContentType, $"{safe}{ext}");
    }

    public async Task DisableAsync(string userId, bool active, CancellationToken ct)
    {
        _access.RequireSupportDesk();
        var user = await _users.FindByIdAsync(userId) ?? throw new AppException("User not found.", 404);
        user.IsActive = active;
        await _users.UpdateAsync(user);
        if (!active)
        {
            var tokens = await _db.RefreshTokens.Where(r => r.UserId == userId && !r.Revoked).ToListAsync(ct);
            foreach (var token in tokens) token.Revoked = true;
            await _db.SaveChangesAsync(ct);
        }
    }

    public async Task<List<AuditDto>> AuditListAsync(CancellationToken ct)
    {
        _access.RequireSupportDesk();
        var rows = await _db.AuditEvents.AsNoTracking().OrderByDescending(a => a.At).Take(200).ToListAsync(ct);
        var userIds = rows.Select(r => r.UserId).Where(id => !string.IsNullOrEmpty(id)).Distinct().ToList();
        var elderIds = rows.Where(r => r.ElderId != null).Select(r => r.ElderId!.Value).Distinct().ToList();
        var names = await _users.Users.AsNoTracking().Where(u => userIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.FullName, ct);
        var elders = await _db.Elders.AsNoTracking().Where(e => elderIds.Contains(e.Id))
            .ToDictionaryAsync(e => e.Id, e => e.FullName, ct);
        return rows.Select(a => new AuditDto(
            a.Id,
            a.UserId,
            names.GetValueOrDefault(a.UserId) ?? "Unknown",
            a.ElderId,
            a.ElderId is int eid ? elders.GetValueOrDefault(eid) : null,
            a.Action,
            a.At,
            a.Ip)).ToList();
    }

    public async Task<FamilyExportDto> ExportAsync(CancellationToken ct)
    {
        var family = await _access.RequireFamilyAsync(ct);
        var elders = await _db.Elders.Where(e => e.FamilyId == family.Id).ToListAsync(ct);
        var elderDtos = elders.Select(CareAccess.MapElder).ToList();
        var ids = elders.Select(e => e.Id).ToList();
        var episodes = await _db.Episodes.Include(e => e.Elder).Where(e => ids.Contains(e.ElderId)).ToListAsync(ct);
        var episodeDtos = episodes
            .Select(e => new EpisodeDto(e.Id, e.ElderId, e.Elder.FullName, e.AgencyId, e.PlanTemplate, e.PlanNotes, e.Active, e.StartDate))
            .ToList();
        var eids = episodes.Select(e => e.Id).ToList();
        var logs = await _db.CareLogs.Where(l => eids.Contains(l.EpisodeId))
            .Select(l => new CareLogDto(l.Id, l.LogDate, l.ComfortScore, l.Meals, l.Mobility, l.Note, l.RecordedAt, l.AuthorUserId))
            .ToListAsync(ct);
        var mar = await _db.MarLines.Where(m => eids.Contains(m.EpisodeId))
            .Select(m => new MarDto(m.Id, m.Drug, m.Dose, m.ScheduledAt, m.Status, m.WitnessName, m.RecordedAt, m.TakenByElder)).ToListAsync(ct);
        var vitals = await _db.VitalLogs.Where(v => eids.Contains(v.EpisodeId))
            .Select(v => new VitalDto(v.Id, v.LogDate, v.Systolic, v.Diastolic, v.Pulse, v.TempC, v.Sugar, v.RecordedAt, v.AuthorUserId)).ToListAsync(ct);
        var incidents = await _db.Incidents.Where(i => eids.Contains(i.EpisodeId))
            .Select(i => new IncidentDto(i.Id, i.Kind, i.Note, i.At, i.AuthorUserId)).ToListAsync(ct);
        var invoices = (await _db.Invoices.Where(i => eids.Contains(i.EpisodeId) && !i.IsCommission).ToListAsync(ct))
            .Select(CareAccess.MapInvoice).ToList();
        await _access.AuditAsync("family.export", elders.FirstOrDefault()?.Id, ct);
        return new FamilyExportDto(elderDtos, episodeDtos, logs, mar, vitals, incidents, invoices);
    }

    public async Task UploadIdPhotoAsync(Stream content, string contentType, CancellationToken ct)
        => await UploadKycDocumentAsync("Id", content, contentType, ct);

    public async Task UploadKycDocumentAsync(string kind, Stream content, string contentType, CancellationToken ct)
    {
        var cg = await _access.RequireCaregiverAsync(ct);
        await UploadKycDocumentForAsync(cg.Id, kind, content, ct);
    }

    public async Task UploadKycDocumentForAsync(int caregiverId, string kind, Stream content, CancellationToken ct)
    {
        var cg = await _db.Caregivers.FirstOrDefaultAsync(c => c.Id == caregiverId, ct)
            ?? throw new AppException("Caregiver profile not found.", 404);
        var (norm, label) = NormalizeKycKind(kind);
        if (norm == "Certificate")
            RequireIdentity(cg);
        var (key, storedType) = await _photos.SaveAsync(content, ct);
        var previous = ReplacesPreviousFile(norm)
            ? await _db.KycDocuments.Where(d => d.CaregiverId == cg.Id && d.Kind == norm).ToListAsync(ct)
            : new List<KycDocument>();
        foreach (var row in previous)
            _db.KycDocuments.Remove(row);
        _db.KycDocuments.Add(new KycDocument { CaregiverId = cg.Id, Kind = norm, Label = label, BlobKey = key, ContentType = storedType });
        if (norm == "Police") cg.BackgroundCheckFlag = true;
        if (norm == "Certificate")
            StampCouncil(cg, true);
        await ReopenCaregiverAsync(cg, ct);
        await _db.SaveChangesAsync(ct);
        foreach (var row in previous)
        {
            if (!string.IsNullOrEmpty(row.BlobKey))
                await _photos.DeleteAsync(row.BlobKey, ct);
        }
    }

    private static (string Kind, string Label) NormalizeKycKind(string kind)
    {
        return kind.Trim().ToLowerInvariant() switch
        {
            "aadhaar" => ("Aadhaar", "Aadhaar photo"),
            "selfie" => ("Selfie", "Face photo"),
            "pan" => ("Pan", "PAN photo"),
            "certificate" => ("Certificate", "Council / nursing certificate"),
            "police" => ("Police", "Police verification letter"),
            "passport" => ("Passport", "Passport"),
            "voter" => ("Voter", "Voter ID"),
            "dl" => ("Dl", "Driving licence"),
            "id" => ("Id", "ID photo"),
            _ => throw new AppException("Use Aadhaar, face photo, PAN, certificate, police letter, passport, voter ID, or driving licence.")
        };
    }

    public static void AssertPassCaregiver(CaregiverProfile cg)
    {
        if (cg.IdKind == IdentityKind.Aadhaar)
        {
            if (!OfflineEkycDone(cg.Aadhaar))
                throw new AppException("Pass is blocked until UIDAI offline eKYC is verified. Only the last 4 digits are stored.");
        }
        else if (string.IsNullOrWhiteSpace(cg.AltIdNumber))
            throw new AppException("Pass is blocked until a passport, voter ID, or driving licence number is on the profile.");
        if (CareKinds.IsClinical(cg.Kind))
        {
            var physio = cg.Kind == CaregiverKind.Physio;
            if (string.IsNullOrWhiteSpace(cg.CouncilName))
                throw new AppException(physio
                    ? "Pass is blocked until the state physiotherapy council is on the profile."
                    : "Pass is blocked until the state nursing council is on the profile.");
            if (string.IsNullOrWhiteSpace(cg.CouncilNumber))
                throw new AppException(physio
                    ? "Pass is blocked until a state physiotherapy council number is on the profile."
                    : "Pass is blocked until a state nursing council RN/RM number is on the profile.");
            if (cg.CouncilExpiry is null || cg.CouncilExpiry.Value.Date < DateTime.UtcNow.Date)
                throw new AppException("Pass is blocked until a current council expiry is on the profile.");
            if (!cg.Documents.Any(d => d.Kind == "Certificate"))
                throw new AppException(physio
                    ? "Pass is blocked until a physiotherapy council certificate photo is uploaded."
                    : "Pass is blocked until a state nursing council certificate photo is uploaded.");
            if (!ConfirmedEducation(cg))
                throw new AppException(physio
                    ? "Pass is blocked until a physiotherapy qualification is saved and the certificate is confirmed to match."
                    : "Pass is blocked until a nursing qualification is saved and the certificate is confirmed to match.");
        }
        else if (!ConfirmedEducation(cg))
            throw new AppException("Pass is blocked until a training certificate is saved and confirmed to match the document.");
        if (cg.IsFresher is null)
            throw new AppException("Pass is blocked until the caregiver says whether they are a fresher.");
        if (cg.IsFresher == false && !ConfirmedExperience(cg))
            throw new AppException("Pass is blocked until a work record is saved and confirmed to match the document.");
        if (!cg.Documents.Any(d => d.Kind == "Police"))
            throw new AppException("Pass is blocked until a police verification letter is uploaded.");
    }

    public static void AssertPassCaregiver(CaregiverProfile cg, IEnumerable<ReviewerCheck>? checks)
    {
        AssertPassCaregiver(cg);
        RequireMatched(checks, ReviewerCheckKinds.Identity, "Pass is blocked until the reviewer records that identity matched.");
        if (!string.IsNullOrWhiteSpace(cg.Pan))
            RequireMatched(checks, ReviewerCheckKinds.Pan, "Pass is blocked until the reviewer records that PAN matched.");
        if (cg.Kind == CaregiverKind.Nurse)
            RequireMatched(checks, ReviewerCheckKinds.Nursing, "Pass is blocked until the reviewer records that the nursing register matched.");
        if (cg.Kind == CaregiverKind.Physio)
            RequireMatched(checks, ReviewerCheckKinds.PhysioCouncil, "Pass is blocked until the reviewer records that the physiotherapy council certificate matched.");
        RequireMatched(checks, ReviewerCheckKinds.Police, "Pass is blocked until the reviewer records that the police letter matched.");
    }

    public static void AssertSubmitOrg(OrgKycCheck check)
    {
        var blocks = OrgSubmitBlockers(check);
        if (blocks.Count > 0)
            throw new AppException(blocks[0]);
    }

    public static void AssertPassOrg(OrgKycCheck check)
    {
        if (check.RequireSubmit && check.SubmittedAt is null)
            throw new AppException("Pass is blocked until the organisation submits the application.");
        AssertSubmitOrg(check);
        RequireMatched(check.ReviewerChecks, ReviewerCheckKinds.Gstin, "Pass is blocked until the reviewer records that GSTIN matched.");
        RequireMatched(check.ReviewerChecks, ReviewerCheckKinds.Pan, "Pass is blocked until the reviewer records that PAN matched.");
        if (LookupService.CinRequired(check.EntityType))
            RequireMatched(check.ReviewerChecks, ReviewerCheckKinds.Cin, "Pass is blocked until the reviewer records that CIN or LLPIN matched.");
        if (check.ClaimsClinicalNursing)
            RequireMatched(check.ReviewerChecks, ReviewerCheckKinds.ClinicalLicence, "Pass is blocked until the reviewer records that the clinical licence matched.");
    }

    public static void RequireAssignReady(CaregiverProfile cg, IEnumerable<ReviewerCheck>? checks)
    {
        if (cg.KycStatus != KycStatus.Passed)
            throw new AppException("Staff KYC is not passed.");
        if (cg.User is { IsActive: false })
            throw new AppException("That account is disabled.");
        if (!cg.Documents.Any(d => d.Kind == "Police"))
            throw new AppException("Assign is blocked until a police verification letter is on the profile.");
        RequireMatched(checks, ReviewerCheckKinds.Police, "Assign is blocked until the police letter is matched.");
    }

    static void RequireMatched(IEnumerable<ReviewerCheck>? checks, string kind, string message)
    {
        if (checks is null || !checks.Any(c => c.CheckKind == kind && c.Matched))
            throw new AppException(message);
    }

    public static List<string> OrgSubmitBlockers(OrgKycCheck check)
    {
        var blocks = new List<string>();
        if (string.IsNullOrWhiteSpace(check.Name)) blocks.Add("Save the organisation name.");
        if (string.IsNullOrWhiteSpace(check.LegalName)) blocks.Add("Save the legal name.");
        if (string.IsNullOrWhiteSpace(check.EntityType)) blocks.Add("Save the organisation type.");
        if (string.IsNullOrWhiteSpace(check.Pan)) blocks.Add("Save the PAN.");
        if (string.IsNullOrWhiteSpace(check.Gstin)) blocks.Add("GSTIN is required before Pass.");
        if (LookupService.CinRequired(check.EntityType) && string.IsNullOrWhiteSpace(check.Cin))
            blocks.Add("Save the CIN or LLPIN.");
        if (string.IsNullOrWhiteSpace(check.Pincode) || string.IsNullOrWhiteSpace(check.Line1))
            blocks.Add("Save the registered address.");
        if (string.IsNullOrWhiteSpace(check.AuthorisedPersonName) || string.IsNullOrWhiteSpace(check.AuthorisedPersonDesignation)
            || string.IsNullOrWhiteSpace(check.AuthorisedPersonMobile) || string.IsNullOrWhiteSpace(check.AuthorisedPersonEmail))
            blocks.Add("Save the authorised person details.");
        if (check.ServicesSavedAt is null)
            blocks.Add("Save the services stage.");
        if (check.ClaimsClinicalNursing)
        {
            if (string.IsNullOrWhiteSpace(check.LicenceNo))
                blocks.Add("Pass is blocked until the clinical establishment or nursing-home licence number is on the profile.");
            if (string.IsNullOrWhiteSpace(check.LicenceAuthority))
                blocks.Add("Save the licence issuing authority.");
            if (check.LicenceExpiry is null || check.LicenceExpiry.Value.Date < DateTime.UtcNow.Date)
                blocks.Add("Save a current clinical licence expiry.");
        }
        var docs = LatestOrgDocs(check.Documents);
        if (!docs.Any(d => d.Kind == "Gst" && d.DetailsMatch))
            blocks.Add("Pass is blocked until the GST certificate is uploaded and confirmed to match the GSTIN.");
        if (!docs.Any(d => d.Kind == "Pan" && d.DetailsMatch))
            blocks.Add("Upload the PAN card and confirm it matches the PAN.");
        if (LookupService.CinRequired(check.EntityType))
        {
            if (!docs.Any(d => d.Kind == "Cin" && d.DetailsMatch))
                blocks.Add("Upload the CIN certificate and confirm it matches the CIN.");
        }
        else if (!docs.Any(d => d.Kind == "Shop" && d.DetailsMatch))
            blocks.Add("Upload the shop or establishment certificate and confirm it matches.");
        if (check.ClaimsClinicalNursing && !docs.Any(d => d.Kind == "Clinical" && d.DetailsMatch))
            blocks.Add("Pass is blocked until the clinical establishment certificate is uploaded and confirmed to match the licence.");
        return blocks;
    }

    public static List<OrgDocument> LatestOrgDocs(IEnumerable<OrgDocument> documents) =>
        documents.GroupBy(d => d.Kind).Select(g => g.OrderByDescending(d => d.Id).First()).ToList();

    public static AdminKycPackDto MapKycPack(CaregiverProfile cg, List<KycDocDto> docs, List<ReviewerCheckDto>? reviewerChecks = null) =>
        new(
            cg.Id, cg.User.FullName, cg.Phone, cg.City, cg.Kind, cg.Years, cg.Languages, cg.Gender,
            cg.HourlyRate, cg.LiveInDayRate, cg.LiveInOk,
            cg.Pan, LookupService.DisplayAadhaar(cg.Aadhaar.Last4), cg.IdKind, cg.AltIdNumber, cg.CouncilNumber, cg.CouncilExpiry, cg.BackgroundCheckFlag,
            cg.Pincode, cg.HouseNumber, cg.Line1, cg.Line2, cg.Nearby,
            cg.Country?.Name, cg.State?.Name, cg.District?.Name,
            cg.KycStatus, cg.KycReason, docs,
            cg.CouncilName, cg.Nuid, cg.Aadhaar.VerifiedAt, cg.Aadhaar.Source, cg.Aadhaar.VerifiedName, cg.Aadhaar.ReferenceId,
            MapEducation(cg), MapExperience(cg), cg.IsFresher, cg.CouncilCompletedAt, OfflineEkycDone(cg.Aadhaar),
            cg.AgencyId != null ? "agency" : cg.HospitalOrgId != null ? "hospital" : null,
            cg.AgencyId ?? cg.HospitalOrgId,
            cg.Agency?.Name ?? cg.Hospital?.Name,
            reviewerChecks);

    static bool ConfirmedEducation(CaregiverProfile cg) =>
        cg.Education.Any(e => e.DetailsMatch && e.DocumentId is > 0);

    static bool ConfirmedExperience(CaregiverProfile cg) =>
        cg.Experience.Any(e => e.DetailsMatch && e.DocumentId is > 0);

    static List<EducationDto> MapEducation(CaregiverProfile cg) =>
        cg.Education.OrderByDescending(e => e.Id)
            .Select(e => new EducationDto(e.Id, e.Qualification, e.Institute, e.YearCompleted, e.DocumentId, e.DetailsMatch))
            .ToList();

    static List<ExperienceDto> MapExperience(CaregiverProfile cg) =>
        cg.Experience.OrderByDescending(e => e.Id)
            .Select(e => new ExperienceDto(e.Id, e.Employer, e.RoleTitle, e.StartedOn, e.EndedOn, e.DocumentId, e.DetailsMatch))
            .ToList();

    public async Task<List<AdminUserDto>> AdminUsersAsync(CancellationToken ct)
    {
        _access.RequireSupportDesk();
        var users = await _users.Users.AsNoTracking().OrderBy(u => u.FullName).Take(200)
            .Select(u => new { u.Id, u.FullName, u.Email, u.PhoneNumber, u.IsActive })
            .ToListAsync(ct);
        var ids = users.Select(u => u.Id).ToList();
        var roles = await (
            from ur in _db.UserRoles.AsNoTracking()
            join r in _db.Roles.AsNoTracking() on ur.RoleId equals r.Id
            where ids.Contains(ur.UserId)
            select new { ur.UserId, r.Name }).ToListAsync(ct);
        var map = roles.GroupBy(x => x.UserId).ToDictionary(g => g.Key, g => g.First().Name ?? "");
        return users.Select(u => new AdminUserDto(u.Id, u.FullName, u.Email ?? "", u.PhoneNumber ?? "", u.IsActive, map.GetValueOrDefault(u.Id) ?? "")).ToList();
    }

    public async Task DeleteMyAccountAsync(CancellationToken ct)
    {
        var user = await _users.FindByIdAsync(_access.RequireUser()) ?? throw new AppException("User not found.", 404);
        user.IsActive = false;
        user.DeletionRequestedAt = DateTime.UtcNow;
        user.PhoneNumber = "deleted";
        await _users.UpdateAsync(user);
        var tokens = await _db.RefreshTokens.Where(r => r.UserId == user.Id && !r.Revoked).ToListAsync(ct);
        foreach (var token in tokens) token.Revoked = true;
        var cg = await _db.Caregivers.FirstOrDefaultAsync(c => c.UserId == user.Id, ct);
        if (cg is not null)
        {
            cg.Aadhaar.Clear();
            cg.AltIdNumber = null;
            cg.Pan = null;
        }
        var elders = await _db.Elders.Where(e => e.UserId == user.Id).ToListAsync(ct);
        foreach (var e in elders)
        {
            e.Aadhaar.Clear();
        }
        await _db.SaveChangesAsync(ct);
        await _access.AuditAsync("account.delete", null, ct);
    }

    public async Task<List<OrgKycQueueDto>> OrgKycQueueAsync(int skip, int take, CancellationToken ct)
    {
        if (_access.Current.Role is not (AppRoles.PlatformAdmin or AppRoles.PlatformVerifier or AppRoles.PlatformSupport))
            throw new AppException("Admin desk only.", 403);
        take = Math.Clamp(take, 1, 100);
        skip = Math.Max(0, skip);
        var agencies = await _db.Agencies.AsNoTracking()
            .Select(a => new OrgKycQueueDto("agency", a.Id, a.Name, a.City, a.KycStatus, a.Documents.Count(), a.SubmittedAt))
            .ToListAsync(ct);
        var hospitals = await _db.Hospitals.AsNoTracking()
            .Select(h => new OrgKycQueueDto("hospital", h.Id, h.Name, h.City, h.KycStatus, h.Documents.Count(), h.SubmittedAt))
            .ToListAsync(ct);
        return agencies.Concat(hospitals)
            .OrderBy(o => o.Status)
            .ThenByDescending(o => o.SubmittedAt != null)
            .ThenBy(o => o.Name)
            .Skip(skip).Take(take).ToList();
    }

    public async Task<OrgKycPackDto> OrgKycPackAsync(string kind, int id, CancellationToken ct)
    {
        _access.RequireKycDesk();
        OrgKycPackDto pack;
        if (kind == "agency")
        {
            var a = await _db.Agencies.Include(x => x.Documents).Include(x => x.Country).Include(x => x.State).Include(x => x.District)
                .FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new AppException("Not found.", 404);
            pack = MapOrg("agency", a) with { ReviewerChecks = await LoadCheckDtosAsync(ReviewerSubjects.Agency, a.Id, ct) };
        }
        else
        {
            var h = await _db.Hospitals.Include(x => x.Documents).Include(x => x.Country).Include(x => x.State).Include(x => x.District)
                .FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new AppException("Not found.", 404);
            pack = MapOrg("hospital", h) with { ReviewerChecks = await LoadCheckDtosAsync(ReviewerSubjects.Hospital, h.Id, ct) };
        }
        var staffQuery = kind == "agency"
            ? _db.Caregivers.AsNoTracking().Where(c => c.AgencyId == id)
            : _db.Caregivers.AsNoTracking().Where(c => c.HospitalOrgId == id);
        var staff = await staffQuery
            .OrderBy(c => c.User.FullName)
            .Select(c => new StaffDto(c.Id, c.User.FullName, c.Kind, c.KycStatus, c.Phone))
            .ToListAsync(ct);
        return pack with { Staff = staff };
    }

    public async Task SetOrgKycAsync(string kind, int id, KycDecisionRequest req, CancellationToken ct)
    {
        _access.RequireKycDesk();
        if (req.Status is not (KycStatus.Passed or KycStatus.Failed)) throw new AppException("Use Pass or Fail.");
        if (req.Status == KycStatus.Failed && string.IsNullOrWhiteSpace(req.Reason)) throw new AppException("Write a reason when KYC fails.");
        if (kind == "agency")
        {
            var a = await _db.Agencies.Include(x => x.Documents).FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new AppException("Not found.", 404);
            if (req.Status == KycStatus.Passed)
                AssertPassOrg(CheckOf(a) with { RequireSubmit = true, ReviewerChecks = await LoadChecksAsync(ReviewerSubjects.Agency, a.Id, ct) });
            a.KycStatus = req.Status;
            a.KycReason = req.Status == KycStatus.Failed ? req.Reason!.Trim() : null;
            if (req.Status == KycStatus.Failed)
            {
                a.SubmittedAt = null;
                await ClearChecksAsync(ReviewerSubjects.Agency, a.Id, ct);
            }
        }
        else
        {
            var h = await _db.Hospitals.Include(x => x.Documents).FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new AppException("Not found.", 404);
            if (req.Status == KycStatus.Passed)
                AssertPassOrg(CheckOf(h) with { RequireSubmit = true, ReviewerChecks = await LoadChecksAsync(ReviewerSubjects.Hospital, h.Id, ct) });
            h.KycStatus = req.Status;
            h.KycReason = req.Status == KycStatus.Failed ? req.Reason!.Trim() : null;
            if (req.Status == KycStatus.Failed)
            {
                h.SubmittedAt = null;
                await ClearChecksAsync(ReviewerSubjects.Hospital, h.Id, ct);
            }
        }
        await _db.SaveChangesAsync(ct);
        await _access.AuditAsync(req.Status == KycStatus.Passed ? "org.verify.pass" : "org.verify.fail", null, ct);
    }

    public async Task UploadOrgDocumentAsync(string kind, Stream content, string contentType, CancellationToken ct)
    {
        var (norm, label) = kind.Trim().ToLowerInvariant() switch
        {
            "gst" => ("Gst", "GST certificate"),
            "pan" => ("Pan", "PAN"),
            "cin" => ("Cin", "CIN"),
            "shop" => ("Shop", "Shop / establishment"),
            "clinical" => ("Clinical", "Clinical establishment / nursing-home certificate"),
            "police" => ("Police", "Police verification"),
            _ => throw new AppException("Use GST, PAN, CIN, shop, clinical, or police.")
        };
        int? agencyId = null;
        int? hospitalId = null;
        if (_access.Current.Role == AppRoles.AgencyAdmin)
            agencyId = (await _access.RequireAgencyAsync(ct)).Id;
        else if (_access.Current.Role == AppRoles.HospitalCoordinator)
            hospitalId = (await _access.RequireHospitalAsync(ct)).HospitalOrgId;
        else throw new AppException("Agency or hospital login required.", 403);
        List<OrgDocument> previous;
        if (agencyId is int aid)
        {
            var a = await _db.Agencies.FirstAsync(x => x.Id == aid, ct);
            RequireOrgOpen(a.KycStatus, a.SubmittedAt);
            previous = await _db.OrgDocuments.Where(d => d.AgencyId == aid && d.Kind == norm).ToListAsync(ct);
            await ReopenAgencyAsync(a, ct);
        }
        else
        {
            var h = await _db.Hospitals.FirstAsync(x => x.Id == hospitalId, ct);
            RequireOrgOpen(h.KycStatus, h.SubmittedAt);
            previous = await _db.OrgDocuments.Where(d => d.HospitalOrgId == hospitalId && d.Kind == norm).ToListAsync(ct);
            await ReopenHospitalAsync(h, ct);
        }
        var (key, storedType) = await _photos.SaveAsync(content, ct, allowPdf: true);
        foreach (var row in previous)
            _db.OrgDocuments.Remove(row);
        _db.OrgDocuments.Add(new OrgDocument { AgencyId = agencyId, HospitalOrgId = hospitalId, Kind = norm, Label = label, BlobKey = key, ContentType = storedType });
        await _db.SaveChangesAsync(ct);
        foreach (var row in previous)
        {
            if (!string.IsNullOrEmpty(row.BlobKey))
                await _photos.DeleteAsync(row.BlobKey, ct);
        }
    }

    public async Task<(Stream Content, string ContentType, string FileName)> OpenOrgDocumentAsync(int id, CancellationToken ct)
    {
        var row = await _db.OrgDocuments.FirstOrDefaultAsync(d => d.Id == id, ct) ?? throw new AppException("Document not found.", 404);
        if (_access.Current.Role is AppRoles.PlatformAdmin or AppRoles.PlatformVerifier) { }
        else if (_access.Current.Role == AppRoles.AgencyAdmin)
        {
            var agency = await _access.RequireAgencyAsync(ct);
            if (row.AgencyId != agency.Id) throw new AppException("Document not found.", 404);
        }
        else if (_access.Current.Role == AppRoles.HospitalCoordinator)
        {
            var h = await _access.RequireHospitalAsync(ct);
            if (row.HospitalOrgId != h.HospitalOrgId) throw new AppException("Document not found.", 404);
        }
        else throw new AppException("Document not found.", 404);
        if (string.IsNullOrEmpty(row.BlobKey)) throw new AppException("File is missing.", 404);
        var file = await _photos.OpenAsync(row.BlobKey, ct) ?? throw new AppException("File is missing.", 404);
        _db.DataAccessLogs.Add(new DataAccessLog { UserId = _access.RequireUser(), Action = "org.doc.open", Detail = $"doc:{id}" });
        await _db.SaveChangesAsync(ct);
        var ext = file.ContentType switch
        {
            "image/png" => ".png",
            "image/webp" => ".webp",
            "application/pdf" => ".pdf",
            _ => ".jpg"
        };
        return (file.Content, file.ContentType, $"{row.Kind}{ext}");
    }

    public async Task<OrgKycPackDto> MyOrgKycAsync(CancellationToken ct)
    {
        if (_access.Current.Role == AppRoles.AgencyAdmin)
        {
            var a = await _access.RequireAgencyAsync(ct);
            a = await _db.Agencies.Include(x => x.Documents).Include(x => x.Country).Include(x => x.State).Include(x => x.District)
                .FirstAsync(x => x.Id == a.Id, ct);
            var agencyUser = await _users.FindByIdAsync(_access.RequireUser());
            return MapOrg("agency", a) with { ContactName = agencyUser?.FullName, ContactPhone = agencyUser?.PhoneNumber };
        }
        var h = await _access.RequireHospitalAsync(ct);
        var org = await _db.Hospitals.Include(x => x.Documents).Include(x => x.Country).Include(x => x.State).Include(x => x.District)
            .FirstAsync(x => x.Id == h.HospitalOrgId, ct);
        var hospitalUser = await _users.FindByIdAsync(_access.RequireUser());
        return MapOrg("hospital", org) with { ContactName = hospitalUser?.FullName, ContactPhone = h.Phone };
    }

    public async Task<AadhaarCheckDto> SubmitOfflineKycAsync(byte[] payload, string? shareCode, CancellationToken ct)
    {
        var result = _identity.Read(payload, shareCode);
        var now = DateTime.UtcNow;
        if (_access.Current.Role == AppRoles.Caregiver)
        {
            var cg = await _access.RequireCaregiverAsync(ct);
            await StampCaregiverAadhaarAsync(cg.Id, result, now, ct);
        }
        else if (_access.Current.Role == AppRoles.Elder)
        {
            var elder = await _db.Elders.FirstOrDefaultAsync(e => e.UserId == _access.RequireUser(), ct)
                ?? throw new AppException("Elder profile not found.", 404);
            elder.Aadhaar.Stamp(result.Last4, result.ReferenceId, result.Name, now, _identity.Source);
        }
        else if (_access.Current.Role == AppRoles.AgencyAdmin)
        {
            var agency = await _access.RequireAgencyAsync(ct);
            RequireOrgOpen(agency.KycStatus, agency.SubmittedAt);
            agency.Aadhaar.Stamp(result.Last4, result.ReferenceId, result.Name, now, _identity.Source);
            await ReopenAgencyAsync(agency, ct);
        }
        else if (_access.Current.Role == AppRoles.HospitalCoordinator)
        {
            var hospital = (await _access.RequireHospitalAsync(ct)).Hospital;
            RequireOrgOpen(hospital.KycStatus, hospital.SubmittedAt);
            hospital.Aadhaar.Stamp(result.Last4, result.ReferenceId, result.Name, now, _identity.Source);
            await ReopenHospitalAsync(hospital, ct);
        }
        else throw new AppException("This login cannot verify Aadhaar.", 403);
        await _db.SaveChangesAsync(ct);
        await _access.AuditAsync("aadhaar.offline", null, ct);
        return new AadhaarCheckDto(LookupService.DisplayAadhaar(result.Last4), now, _identity.Source, result.Name);
    }

    public async Task UpdatePracticeLicenceAsync(PracticeLicenceRequest req, CancellationToken ct)
    {
        var cg = await _access.RequireCaregiverAsync(ct);
        await UpdatePracticeLicenceForAsync(cg.Id, req, ct);
    }

    public async Task UpdatePracticeLicenceForAsync(int caregiverId, PracticeLicenceRequest req, CancellationToken ct)
    {
        var cg = await _db.Caregivers.FirstOrDefaultAsync(c => c.Id == caregiverId, ct)
            ?? throw new AppException("Caregiver profile not found.", 404);
        if (!CareKinds.IsClinical(cg.Kind))
            throw new AppException("Council registration is only for a nurse or physio.");
        RequireIdentity(cg);
        LookupService.RequireClinicalCouncil(cg.Kind, req.CouncilName, req.CouncilNumber, req.CouncilExpiry);
        cg.CouncilName = req.CouncilName.Trim();
        cg.CouncilNumber = req.CouncilNumber.Trim();
        cg.CouncilExpiry = req.CouncilExpiry;
        cg.Nuid = LookupService.OptionalNuid(cg.Kind, req.Nuid);
        var hasCertificate = await _db.KycDocuments.AnyAsync(d => d.CaregiverId == cg.Id && d.Kind == "Certificate", ct);
        StampCouncil(cg, hasCertificate);
        await ReopenCaregiverAsync(cg, ct);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<AadhaarCheckDto> SubmitOfflineKycForAsync(int caregiverId, byte[] payload, string? shareCode, CancellationToken ct)
    {
        var result = _identity.Read(payload, shareCode);
        var now = DateTime.UtcNow;
        await StampCaregiverAadhaarAsync(caregiverId, result, now, ct);
        await _db.SaveChangesAsync(ct);
        await _access.AuditAsync("aadhaar.offline", null, ct);
        return new AadhaarCheckDto(LookupService.DisplayAadhaar(result.Last4), now, _identity.Source, result.Name);
    }

    async Task StampCaregiverAadhaarAsync(int caregiverId, OfflineKycResult result, DateTime now, CancellationToken ct)
    {
        var cg = await _db.Caregivers.FirstOrDefaultAsync(c => c.Id == caregiverId, ct)
            ?? throw new AppException("Caregiver profile not found.", 404);
        cg.Aadhaar.Stamp(result.Last4, result.ReferenceId, result.Name, now, _identity.Source);
        cg.AadhaarConsent = true;
        cg.IdKind = IdentityKind.Aadhaar;
        await ReopenCaregiverAsync(cg, ct);
    }

    public async Task AddEducationAsync(string qualification, string institute, int year, Stream content, CancellationToken ct)
    {
        var cg = await _access.RequireCaregiverAsync(ct);
        await AddEducationForAsync(cg.Id, qualification, institute, year, content, ct);
    }

    public async Task AddEducationForAsync(int caregiverId, string qualification, string institute, int year, Stream content, CancellationToken ct)
    {
        if (year < 1950 || year > DateTime.UtcNow.Year)
            throw new AppException("Year completed must be a real year.");
        if (string.IsNullOrWhiteSpace(qualification) || qualification.Trim().Length < 2)
            throw new AppException("Write the qualification.");
        if (string.IsNullOrWhiteSpace(institute) || institute.Trim().Length < 2)
            throw new AppException("Write the institute or school.");
        var cg = await _db.Caregivers.FirstOrDefaultAsync(c => c.Id == caregiverId, ct)
            ?? throw new AppException("Caregiver profile not found.", 404);
        await RequireReadyForQualificationAsync(cg, ct);
        var (key, storedType) = await _photos.SaveAsync(content, ct);
        var doc = new KycDocument
        {
            CaregiverId = cg.Id,
            Kind = "Education",
            Label = qualification.Trim(),
            BlobKey = key,
            ContentType = storedType
        };
        _db.KycDocuments.Add(doc);
        _db.CaregiverEducations.Add(new CaregiverEducation
        {
            CaregiverId = cg.Id,
            Qualification = qualification.Trim(),
            Institute = institute.Trim(),
            YearCompleted = year,
            Document = doc,
            DetailsMatch = true
        });
        await ReopenCaregiverAsync(cg, ct);
        await _db.SaveChangesAsync(ct);
    }

    public async Task ConfirmEducationAsync(int id, CancellationToken ct)
    {
        var cg = await _access.RequireCaregiverAsync(ct);
        await ConfirmEducationForAsync(cg.Id, id, ct);
    }

    public async Task ConfirmEducationForAsync(int caregiverId, int id, CancellationToken ct)
    {
        var cg = await _db.Caregivers.FirstOrDefaultAsync(c => c.Id == caregiverId, ct)
            ?? throw new AppException("Caregiver profile not found.", 404);
        var row = await _db.CaregiverEducations.FirstOrDefaultAsync(e => e.Id == id && e.CaregiverId == cg.Id, ct)
            ?? throw new AppException("Education record not found.", 404);
        if (row.DocumentId is null)
            throw new AppException("Upload the certificate before confirming it matches these details.");
        row.DetailsMatch = true;
        await ReopenCaregiverAsync(cg, ct);
        await _db.SaveChangesAsync(ct);
    }

    public async Task AddExperienceAsync(string employer, string roleTitle, DateTime startedOn, DateTime? endedOn, Stream content, CancellationToken ct)
    {
        var cg = await _access.RequireCaregiverAsync(ct);
        await AddExperienceForAsync(cg.Id, employer, roleTitle, startedOn, endedOn, content, ct);
    }

    public async Task AddExperienceForAsync(int caregiverId, string employer, string roleTitle, DateTime startedOn, DateTime? endedOn, Stream content, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(employer) || employer.Trim().Length < 2)
            throw new AppException("Write the employer or household.");
        if (string.IsNullOrWhiteSpace(roleTitle) || roleTitle.Trim().Length < 2)
            throw new AppException("Write the role.");
        if (startedOn.Date > DateTime.UtcNow.Date)
            throw new AppException("Start date cannot be in the future.");
        if (endedOn is not null && endedOn.Value.Date < startedOn.Date)
            throw new AppException("End date cannot be before the start date.");
        var cg = await _db.Caregivers.FirstOrDefaultAsync(c => c.Id == caregiverId, ct)
            ?? throw new AppException("Caregiver profile not found.", 404);
        await RequireReadyForExperienceAsync(cg, ct);
        var (key, storedType) = await _photos.SaveAsync(content, ct);
        var doc = new KycDocument
        {
            CaregiverId = cg.Id,
            Kind = "Experience",
            Label = employer.Trim(),
            BlobKey = key,
            ContentType = storedType
        };
        _db.KycDocuments.Add(doc);
        _db.CaregiverExperiences.Add(new CaregiverExperience
        {
            CaregiverId = cg.Id,
            Employer = employer.Trim(),
            RoleTitle = roleTitle.Trim(),
            StartedOn = startedOn.Date,
            EndedOn = endedOn?.Date,
            Document = doc,
            DetailsMatch = true
        });
        cg.IsFresher = false;
        await ReopenCaregiverAsync(cg, ct);
        await _db.SaveChangesAsync(ct);
    }

    public async Task ConfirmExperienceAsync(int id, CancellationToken ct)
    {
        var cg = await _access.RequireCaregiverAsync(ct);
        await ConfirmExperienceForAsync(cg.Id, id, ct);
    }

    public async Task ConfirmExperienceForAsync(int caregiverId, int id, CancellationToken ct)
    {
        var cg = await _db.Caregivers.FirstOrDefaultAsync(c => c.Id == caregiverId, ct)
            ?? throw new AppException("Caregiver profile not found.", 404);
        var row = await _db.CaregiverExperiences.FirstOrDefaultAsync(e => e.Id == id && e.CaregiverId == cg.Id, ct)
            ?? throw new AppException("Work record not found.", 404);
        if (row.DocumentId is null)
            throw new AppException("Upload the supporting document before confirming it matches these details.");
        row.DetailsMatch = true;
        await ReopenCaregiverAsync(cg, ct);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<OrgKycPackDto> UpdateOrgLicenceAsync(OrgLicenceRequest req, CancellationToken ct)
    {
        var licence = LookupService.RequireClinicalLicence(req.ClaimsClinicalNursing, req.ClinicalLicenceNo, req.ClinicalLicenceAuthority, req.ClinicalLicenceExpiry, requireExpiry: true);
        if (_access.Current.Role == AppRoles.AgencyAdmin)
        {
            var agency = await _access.RequireAgencyAsync(ct);
            RequireOrgOpen(agency.KycStatus, agency.SubmittedAt);
            agency.ClaimsClinicalNursing = req.ClaimsClinicalNursing;
            agency.ClinicalLicenceNo = licence.Number;
            agency.ClinicalLicenceAuthority = licence.Authority;
            agency.ClinicalLicenceExpiry = licence.Expiry;
            agency.ServicesSavedAt = DateTime.UtcNow;
            await ReopenAgencyAsync(agency, ct);
            await _db.SaveChangesAsync(ct);
            return await MyOrgKycAsync(ct);
        }
        var hospital = (await _access.RequireHospitalAsync(ct)).Hospital;
        RequireOrgOpen(hospital.KycStatus, hospital.SubmittedAt);
        hospital.ClaimsClinicalNursing = req.ClaimsClinicalNursing;
        hospital.ClinicalLicenceNo = licence.Number;
        hospital.ClinicalLicenceAuthority = licence.Authority;
        hospital.ClinicalLicenceExpiry = licence.Expiry;
        hospital.ServicesSavedAt = DateTime.UtcNow;
        await ReopenHospitalAsync(hospital, ct);
        await _db.SaveChangesAsync(ct);
        return await MyOrgKycAsync(ct);
    }

    public async Task ConfirmOrgDocumentAsync(int id, CancellationToken ct)
    {
        var row = await _db.OrgDocuments.FirstOrDefaultAsync(d => d.Id == id, ct)
            ?? throw new AppException("Document not found.", 404);
        if (_access.Current.Role == AppRoles.AgencyAdmin)
        {
            var agency = await _access.RequireAgencyAsync(ct);
            if (row.AgencyId != agency.Id) throw new AppException("Document not found.", 404);
            RequireOrgOpen(agency.KycStatus, agency.SubmittedAt);
            row.DetailsMatch = true;
            await ReopenAgencyAsync(agency, ct);
        }
        else if (_access.Current.Role == AppRoles.HospitalCoordinator)
        {
            var hospital = (await _access.RequireHospitalAsync(ct)).Hospital;
            if (row.HospitalOrgId != hospital.Id) throw new AppException("Document not found.", 404);
            RequireOrgOpen(hospital.KycStatus, hospital.SubmittedAt);
            row.DetailsMatch = true;
            await ReopenHospitalAsync(hospital, ct);
        }
        else throw new AppException("Agency or hospital login required.", 403);
        await _db.SaveChangesAsync(ct);
    }

    public async Task SetFresherAsync(bool isFresher, CancellationToken ct)
    {
        var cg = await _access.RequireCaregiverAsync(ct);
        await SetFresherForAsync(cg.Id, isFresher, ct);
    }

    public async Task SetFresherForAsync(int caregiverId, bool isFresher, CancellationToken ct)
    {
        var cg = await _db.Caregivers.FirstOrDefaultAsync(c => c.Id == caregiverId, ct)
            ?? throw new AppException("Caregiver profile not found.", 404);
        await RequireReadyForExperienceAsync(cg, ct);
        cg.IsFresher = isFresher;
        await ReopenCaregiverAsync(cg, ct);
        await _db.SaveChangesAsync(ct);
    }

    public static bool OfflineEkycDone(AadhaarCheck aadhaar) =>
        aadhaar.VerifiedAt is not null && aadhaar.Source == AadhaarSource.OfflineXml && aadhaar.Last4 is { Length: 4 };

    public static bool IdentityDone(CaregiverProfile cg) =>
        cg.IdKind == IdentityKind.Aadhaar ? OfflineEkycDone(cg.Aadhaar) : !string.IsNullOrWhiteSpace(cg.AltIdNumber);

    public static bool ReplacesPreviousFile(string kind) =>
        kind is "Aadhaar" or "Selfie" or "Pan" or "Certificate" or "Police" or "Passport" or "Voter" or "Dl" or "Id";

    static void RequireIdentity(CaregiverProfile cg)
    {
        if (IdentityDone(cg)) return;
        throw new AppException(cg.IdKind == IdentityKind.Aadhaar
            ? "Complete UIDAI offline eKYC before this stage."
            : "Complete identity before this stage.");
    }

    async Task RequireReadyForQualificationAsync(CaregiverProfile cg, CancellationToken ct)
    {
        RequireIdentity(cg);
        if (!CareKinds.IsClinical(cg.Kind) || cg.CouncilCompletedAt is not null) return;
        var hasCertificate = await _db.KycDocuments.AnyAsync(d => d.CaregiverId == cg.Id && d.Kind == "Certificate", ct);
        StampCouncil(cg, hasCertificate);
        if (cg.CouncilCompletedAt is not null) return;
        throw new AppException(cg.Kind == CaregiverKind.Physio
            ? "Complete the state physiotherapy council stage before a qualification."
            : "Complete the state nursing council stage before a qualification.");
    }

    async Task RequireReadyForExperienceAsync(CaregiverProfile cg, CancellationToken ct)
    {
        await RequireReadyForQualificationAsync(cg, ct);
        var ready = await _db.CaregiverEducations.AnyAsync(e => e.CaregiverId == cg.Id && e.DetailsMatch && e.DocumentId != null, ct);
        if (!ready)
            throw new AppException("Add a qualification before work experience.");
    }

    static void StampCouncil(CaregiverProfile cg, bool hasCertificate)
    {
        var ready = CareKinds.IsClinical(cg.Kind)
            && !string.IsNullOrWhiteSpace(cg.CouncilName)
            && !string.IsNullOrWhiteSpace(cg.CouncilNumber)
            && cg.CouncilExpiry is not null
            && cg.CouncilExpiry.Value.Date >= DateTime.UtcNow.Date
            && hasCertificate;
        if (!ready)
        {
            cg.CouncilCompletedAt = null;
            return;
        }
        cg.CouncilCompletedAt ??= DateTime.UtcNow;
    }

    async Task ReopenCaregiverAsync(CaregiverProfile row, CancellationToken ct)
    {
        await ClearChecksAsync(ReviewerSubjects.Caregiver, row.Id, ct);
        if (row.KycStatus != KycStatus.Failed) return;
        row.KycStatus = KycStatus.Pending;
        row.KycReason = null;
    }

    async Task ReopenAgencyAsync(Agency row, CancellationToken ct)
    {
        await ClearChecksAsync(ReviewerSubjects.Agency, row.Id, ct);
        if (row.KycStatus != KycStatus.Failed) return;
        row.KycStatus = KycStatus.Pending;
        row.KycReason = null;
    }

    async Task ReopenHospitalAsync(HospitalOrg row, CancellationToken ct)
    {
        await ClearChecksAsync(ReviewerSubjects.Hospital, row.Id, ct);
        if (row.KycStatus != KycStatus.Failed) return;
        row.KycStatus = KycStatus.Pending;
        row.KycReason = null;
    }

    public async Task<List<ReviewerCheckDto>> SaveCaregiverCheckAsync(int caregiverId, ReviewerCheckRequest req, CancellationToken ct)
    {
        _access.RequireKycDesk();
        var exists = await _db.Caregivers.AnyAsync(c => c.Id == caregiverId, ct);
        if (!exists) throw new AppException("Not found.", 404);
        await SaveCheckAsync(ReviewerSubjects.Caregiver, caregiverId, req, CaregiverCheckKinds, ct);
        return await LoadCheckDtosAsync(ReviewerSubjects.Caregiver, caregiverId, ct);
    }

    public async Task SaveCaregiverCheckForOrgAsync(int caregiverId, ReviewerCheckRequest req, CancellationToken ct)
    {
        await SaveCheckAsync(ReviewerSubjects.Caregiver, caregiverId, req, CaregiverCheckKinds, ct);
    }

    public async Task<List<ReviewerCheckDto>> SaveOrgCheckAsync(string kind, int id, ReviewerCheckRequest req, CancellationToken ct)
    {
        _access.RequireKycDesk();
        var subject = kind == "hospital" ? ReviewerSubjects.Hospital : kind == "agency" ? ReviewerSubjects.Agency : throw new AppException("Use agency or hospital.");
        if (subject == ReviewerSubjects.Agency && !await _db.Agencies.AnyAsync(a => a.Id == id, ct))
            throw new AppException("Not found.", 404);
        if (subject == ReviewerSubjects.Hospital && !await _db.Hospitals.AnyAsync(h => h.Id == id, ct))
            throw new AppException("Not found.", 404);
        await SaveCheckAsync(subject, id, req, OrgCheckKinds, ct);
        return await LoadCheckDtosAsync(subject, id, ct);
    }

    public Task<List<ReviewerCheck>> LoadChecksAsync(string subjectKind, int subjectId, CancellationToken ct) =>
        _db.ReviewerChecks.Where(c => c.SubjectKind == subjectKind && c.SubjectId == subjectId).ToListAsync(ct);

    public async Task<List<ReviewerCheckDto>> LoadCheckDtosAsync(string subjectKind, int subjectId, CancellationToken ct) =>
        (await LoadChecksAsync(subjectKind, subjectId, ct))
            .OrderBy(c => c.CheckKind)
            .Select(c => new ReviewerCheckDto(c.CheckKind, c.Matched, c.Note, c.At))
            .ToList();

    public async Task ClearChecksAsync(string subjectKind, int subjectId, CancellationToken ct)
    {
        var rows = await _db.ReviewerChecks.Where(c => c.SubjectKind == subjectKind && c.SubjectId == subjectId).ToListAsync(ct);
        if (rows.Count == 0) return;
        _db.ReviewerChecks.RemoveRange(rows);
    }

    static readonly HashSet<string> CaregiverCheckKinds = [ReviewerCheckKinds.Identity, ReviewerCheckKinds.Pan, ReviewerCheckKinds.Nursing, ReviewerCheckKinds.PhysioCouncil, ReviewerCheckKinds.Police];
    static readonly HashSet<string> OrgCheckKinds = [ReviewerCheckKinds.Gstin, ReviewerCheckKinds.Pan, ReviewerCheckKinds.Cin, ReviewerCheckKinds.ClinicalLicence];

    async Task SaveCheckAsync(string subjectKind, int subjectId, ReviewerCheckRequest req, HashSet<string> allowed, CancellationToken ct)
    {
        var kind = (req.Kind ?? "").Trim();
        if (!allowed.Contains(kind)) throw new AppException("Use a known reviewer check.");
        var note = string.IsNullOrWhiteSpace(req.Note) ? null : req.Note.Trim();
        if (note is { Length: > 400 }) throw new AppException("Keep the note under 400 characters.");
        var row = await _db.ReviewerChecks.FirstOrDefaultAsync(c => c.SubjectKind == subjectKind && c.SubjectId == subjectId && c.CheckKind == kind, ct);
        if (row is null)
        {
            _db.ReviewerChecks.Add(new ReviewerCheck
            {
                SubjectKind = subjectKind,
                SubjectId = subjectId,
                CheckKind = kind,
                Matched = req.Matched,
                Note = note,
                ReviewerUserId = _access.RequireUser(),
                At = DateTime.UtcNow
            });
        }
        else
        {
            row.Matched = req.Matched;
            row.Note = note;
            row.ReviewerUserId = _access.RequireUser();
            row.At = DateTime.UtcNow;
        }
        await _db.SaveChangesAsync(ct);
        await _access.AuditAsync(req.Matched ? "kyc.check.match" : "kyc.check.mismatch", null, ct);
    }

    public async Task<OrgKycPackDto> UpdateOrgProfileAsync(OrgProfileRequest req, CancellationToken ct)
    {
        var entity = LookupService.RequireEntityType(req.EntityType);
        var pan = LookupService.RequirePan(req.Pan);
        var gstin = LookupService.RequireGstin(req.Gstin);
        var cin = LookupService.RequireCin(entity, req.Cin);
        var name = LookupService.RequirePersonName(req.Name, "organisation name");
        var legal = LookupService.RequirePersonName(req.LegalName, "legal name");
        var addr = await _lookup.ResolveAddressAsync(req.Address, ct);
        var line = LookupService.FormatLine(addr);
        if (_access.Current.Role == AppRoles.AgencyAdmin)
        {
            var agency = await _access.RequireAgencyAsync(ct);
            RequireOrgOpen(agency.KycStatus, agency.SubmittedAt);
            agency.Name = name;
            agency.LegalName = legal;
            agency.EntityType = entity;
            agency.Pan = pan;
            agency.Gstin = gstin;
            agency.Cin = cin;
            agency.Address = line;
            ApplyAddress(agency, addr);
            await ReopenAgencyAsync(agency, ct);
            await _db.SaveChangesAsync(ct);
            return await MyOrgKycAsync(ct);
        }
        var hospital = (await _access.RequireHospitalAsync(ct)).Hospital;
        RequireOrgOpen(hospital.KycStatus, hospital.SubmittedAt);
        hospital.Name = name;
        hospital.LegalName = legal;
        hospital.EntityType = entity;
        hospital.Pan = pan;
        hospital.Gstin = gstin;
        hospital.Cin = cin;
        hospital.Address = line;
        ApplyAddress(hospital, addr);
        await ReopenHospitalAsync(hospital, ct);
        await _db.SaveChangesAsync(ct);
        return await MyOrgKycAsync(ct);
    }

    public async Task<OrgKycPackDto> UpdateOrgAuthorisedPersonAsync(OrgAuthorisedPersonRequest req, CancellationToken ct)
    {
        var name = LookupService.RequirePersonName(req.Name, "authorised person name");
        var designation = LookupService.RequirePersonName(req.Designation, "designation");
        var mobile = LookupService.RequireMobile(req.Mobile);
        var email = LookupService.RequireEmail(req.Email);
        if (_access.Current.Role == AppRoles.AgencyAdmin)
        {
            var agency = await _access.RequireAgencyAsync(ct);
            RequireOrgOpen(agency.KycStatus, agency.SubmittedAt);
            agency.AuthorisedPersonName = name;
            agency.AuthorisedPersonDesignation = designation;
            agency.AuthorisedPersonMobile = mobile;
            agency.AuthorisedPersonEmail = email;
            await ReopenAgencyAsync(agency, ct);
            await _db.SaveChangesAsync(ct);
            return await MyOrgKycAsync(ct);
        }
        var hospital = (await _access.RequireHospitalAsync(ct)).Hospital;
        RequireOrgOpen(hospital.KycStatus, hospital.SubmittedAt);
        hospital.AuthorisedPersonName = name;
        hospital.AuthorisedPersonDesignation = designation;
        hospital.AuthorisedPersonMobile = mobile;
        hospital.AuthorisedPersonEmail = email;
        await ReopenHospitalAsync(hospital, ct);
        await _db.SaveChangesAsync(ct);
        return await MyOrgKycAsync(ct);
    }

    public async Task<OrgKycPackDto> SubmitOrgKycAsync(CancellationToken ct)
    {
        if (_access.Current.Role == AppRoles.AgencyAdmin)
        {
            var agency = await _access.RequireAgencyAsync(ct);
            agency = await _db.Agencies.Include(x => x.Documents).FirstAsync(x => x.Id == agency.Id, ct);
            RequireOrgOpen(agency.KycStatus, agency.SubmittedAt);
            AssertSubmitOrg(CheckOf(agency));
            agency.SubmittedAt = DateTime.UtcNow;
            agency.KycStatus = KycStatus.Pending;
            agency.KycReason = null;
            await _db.SaveChangesAsync(ct);
            await _access.AuditAsync("org.kyc.submit", null, ct);
            return await MyOrgKycAsync(ct);
        }
        var hospital = (await _access.RequireHospitalAsync(ct)).Hospital;
        hospital = await _db.Hospitals.Include(x => x.Documents).FirstAsync(x => x.Id == hospital.Id, ct);
        RequireOrgOpen(hospital.KycStatus, hospital.SubmittedAt);
        AssertSubmitOrg(CheckOf(hospital));
        hospital.SubmittedAt = DateTime.UtcNow;
        hospital.KycStatus = KycStatus.Pending;
        hospital.KycReason = null;
        await _db.SaveChangesAsync(ct);
        await _access.AuditAsync("org.kyc.submit", null, ct);
        return await MyOrgKycAsync(ct);
    }

    public static bool TaxChanged(string? currentGstin, string? currentPan, string? gstin, string? pan) =>
        !SameTax(currentGstin, gstin) || !SameTax(currentPan, pan);

    public static void ReopenOrgIfTaxChanged(Agency row, string? gstin, string? pan)
    {
        if (!TaxChanged(row.Gstin, row.Pan, gstin, pan)) return;
        if (row.SubmittedAt is null && row.KycStatus != KycStatus.Passed) return;
        row.KycStatus = KycStatus.Pending;
        row.KycReason = null;
        row.SubmittedAt = null;
    }

    public static void ReopenOrgIfTaxChanged(HospitalOrg row, string? gstin, string? pan)
    {
        if (!TaxChanged(row.Gstin, row.Pan, gstin, pan)) return;
        if (row.SubmittedAt is null && row.KycStatus != KycStatus.Passed) return;
        row.KycStatus = KycStatus.Pending;
        row.KycReason = null;
        row.SubmittedAt = null;
    }

    static bool SameTax(string? left, string? right) =>
        string.Equals((left ?? "").Trim(), (right ?? "").Trim(), StringComparison.OrdinalIgnoreCase);

    static void RequireOrgOpen(KycStatus status, DateTime? submittedAt)
    {
        if (status == KycStatus.Passed)
            throw new AppException("This organisation is already passed.");
        if (submittedAt is not null && status == KycStatus.Pending)
            throw new AppException("This application is submitted for review.");
    }

    static void ApplyAddress(IHasPostalAddress target, ResolvedAddress addr)
    {
        target.City = addr.City;
        target.CountryId = addr.CountryId;
        target.StateId = addr.StateId;
        target.DistrictId = addr.DistrictId;
        target.Pincode = addr.Pincode;
        target.HouseNumber = addr.HouseNumber;
        target.Line1 = addr.Line1;
        target.Line2 = addr.Line2;
        target.Nearby = addr.Nearby;
    }

    static OrgKycCheck CheckOf(Agency row) =>
        new(row.Name, row.LegalName, row.EntityType, row.Pan, row.Gstin, row.Cin, row.Pincode, row.Line1,
            row.AuthorisedPersonName, row.AuthorisedPersonDesignation, row.AuthorisedPersonMobile, row.AuthorisedPersonEmail,
            row.ClaimsClinicalNursing, row.ClinicalLicenceNo, row.ClinicalLicenceAuthority, row.ClinicalLicenceExpiry,
            row.ServicesSavedAt, row.Documents, row.SubmittedAt);

    static OrgKycCheck CheckOf(HospitalOrg row) =>
        new(row.Name, row.LegalName, row.EntityType, row.Pan, row.Gstin, row.Cin, row.Pincode, row.Line1,
            row.AuthorisedPersonName, row.AuthorisedPersonDesignation, row.AuthorisedPersonMobile, row.AuthorisedPersonEmail,
            row.ClaimsClinicalNursing, row.ClinicalLicenceNo, row.ClinicalLicenceAuthority, row.ClinicalLicenceExpiry,
            row.ServicesSavedAt, row.Documents, row.SubmittedAt);

    static List<KycDocDto> MapOrgDocs(IEnumerable<OrgDocument> documents) =>
        LatestOrgDocs(documents).Select(d => new KycDocDto(d.Id, d.Kind, d.Label, d.ContentType, d.DetailsMatch)).ToList();

    static OrgKycPackDto MapOrg(string kind, Agency row) =>
        new(kind, row.Id, row.Name, row.LegalName, row.Pan, row.Gstin, row.Cin, row.ClaimsClinicalNursing, row.KycStatus, row.KycReason,
            MapOrgDocs(row.Documents),
            row.ClinicalLicenceNo, row.ClinicalLicenceAuthority, LookupService.DisplayAadhaar(row.Aadhaar.Last4), row.Aadhaar.VerifiedAt, row.Aadhaar.Source, row.Aadhaar.VerifiedName,
            EntityType: row.EntityType, AuthorisedPersonName: row.AuthorisedPersonName, AuthorisedPersonDesignation: row.AuthorisedPersonDesignation,
            AuthorisedPersonMobile: row.AuthorisedPersonMobile, AuthorisedPersonEmail: row.AuthorisedPersonEmail,
            ClinicalLicenceExpiry: row.ClinicalLicenceExpiry, ServicesSavedAt: row.ServicesSavedAt, SubmittedAt: row.SubmittedAt,
            Address: row.Address, City: row.City, Pincode: row.Pincode, HouseNumber: row.HouseNumber, Line1: row.Line1, Line2: row.Line2, Nearby: row.Nearby,
            CountryId: row.CountryId, StateId: row.StateId, DistrictId: row.DistrictId);

    static OrgKycPackDto MapOrg(string kind, HospitalOrg row) =>
        new(kind, row.Id, row.Name, row.LegalName, row.Pan, row.Gstin, row.Cin, row.ClaimsClinicalNursing, row.KycStatus, row.KycReason,
            MapOrgDocs(row.Documents),
            row.ClinicalLicenceNo, row.ClinicalLicenceAuthority, LookupService.DisplayAadhaar(row.Aadhaar.Last4), row.Aadhaar.VerifiedAt, row.Aadhaar.Source, row.Aadhaar.VerifiedName,
            EntityType: row.EntityType, AuthorisedPersonName: row.AuthorisedPersonName, AuthorisedPersonDesignation: row.AuthorisedPersonDesignation,
            AuthorisedPersonMobile: row.AuthorisedPersonMobile, AuthorisedPersonEmail: row.AuthorisedPersonEmail,
            ClinicalLicenceExpiry: row.ClinicalLicenceExpiry, ServicesSavedAt: row.ServicesSavedAt, SubmittedAt: row.SubmittedAt,
            Address: row.Address, City: row.City, Pincode: row.Pincode, HouseNumber: row.HouseNumber, Line1: row.Line1, Line2: row.Line2, Nearby: row.Nearby,
            CountryId: row.CountryId, StateId: row.StateId, DistrictId: row.DistrictId);

    public async Task<DeskTicketDto> OpenTicketAsync(DeskTicketRequest req, CancellationToken ct)
    {
        var kind = req.Kind.Trim().ToLowerInvariant();
        if (kind is not ("export" or "correction" or "deletion" or "grievance"))
            throw new AppException("Use export, correction, deletion, or grievance.");
        if (string.IsNullOrWhiteSpace(req.Detail)) throw new AppException("Write the request.");
        var row = new DeskTicket { UserId = _access.RequireUser(), Kind = kind, Detail = req.Detail.Trim() };
        _db.DeskTickets.Add(row);
        await _db.SaveChangesAsync(ct);
        return new DeskTicketDto(row.Id, row.Kind, row.Detail, row.Status, row.OpenedAt, row.AcknowledgedAt, row.ClosedAt);
    }

    public async Task<List<DeskTicketDto>> TicketsAsync(CancellationToken ct)
    {
        _access.RequireSupportDesk();
        return await _db.DeskTickets.OrderByDescending(t => t.Id).Take(100)
            .Select(t => new DeskTicketDto(t.Id, t.Kind, t.Detail, t.Status, t.OpenedAt, t.AcknowledgedAt, t.ClosedAt))
            .ToListAsync(ct);
    }

    public async Task AckTicketAsync(int id, bool close, CancellationToken ct)
    {
        _access.RequireSupportDesk();
        var row = await _db.DeskTickets.FirstOrDefaultAsync(t => t.Id == id, ct) ?? throw new AppException("Not found.", 404);
        row.AcknowledgedAt ??= DateTime.UtcNow;
        if (close)
        {
            row.ClosedAt = DateTime.UtcNow;
            row.Status = "closed";
        }
        else row.Status = "acknowledged";
        await _db.SaveChangesAsync(ct);
    }

    public async Task SuspendOrgAsync(OrgSuspendRequest req, CancellationToken ct)
    {
        _access.RequireSupportDesk();
        if (req.Kind == "agency")
        {
            var row = await _db.Agencies.FirstOrDefaultAsync(a => a.Id == req.Id, ct) ?? throw new AppException("Not found.", 404);
            row.Suspended = req.Suspended;
        }
        else if (req.Kind == "hospital")
        {
            var row = await _db.Hospitals.FirstOrDefaultAsync(h => h.Id == req.Id, ct) ?? throw new AppException("Not found.", 404);
            row.Suspended = req.Suspended;
        }
        else throw new AppException("Use agency or hospital.");
        await _db.SaveChangesAsync(ct);
        await _access.AuditAsync(req.Suspended ? "org.suspend" : "org.unsuspend", null, ct);
    }
}

public record OrgKycCheck(
    string? Name, string? LegalName, string? EntityType, string? Pan, string? Gstin, string? Cin, string? Pincode, string? Line1,
    string? AuthorisedPersonName, string? AuthorisedPersonDesignation, string? AuthorisedPersonMobile, string? AuthorisedPersonEmail,
    bool ClaimsClinicalNursing, string? LicenceNo, string? LicenceAuthority, DateTime? LicenceExpiry,
    DateTime? ServicesSavedAt, IEnumerable<OrgDocument> Documents, DateTime? SubmittedAt, bool RequireSubmit = true,
    IEnumerable<ReviewerCheck>? ReviewerChecks = null);
