using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SevaSetu.Application.Dtos;
using SevaSetu.Application.Services;
using SevaSetu.Domain;

namespace SevaSetu.Api.Controllers;

[ApiController]
[Route("api/v1")]
public class KycController(KycService kyc, LaunchCheckService launch) : ControllerBase
{
    [HttpGet("family/export")]
    [Authorize(Roles = AppRoles.Family)]
    public async Task<IActionResult> Export(CancellationToken ct)
    {
        var data = await kyc.ExportAsync(ct);
        var bytes = FamilyExcel.Workbook(data);
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "aaosaharabane-export.xlsx");
    }
    [HttpGet("admin/kyc")]
    [Authorize(Roles = AppRoles.KycDesk)]
    public async Task<ActionResult<List<AdminKycQueueDto>>> KycQueue([FromQuery] int skip = 0, [FromQuery] int take = 50, CancellationToken ct = default) => Ok(await kyc.KycQueueAsync(skip, take, ct));
    [HttpGet("admin/kyc/{caregiverId:int}")]
    [Authorize(Roles = AppRoles.KycDesk)]
    public async Task<ActionResult<AdminKycPackDto>> KycPack(int caregiverId, CancellationToken ct) => Ok(await kyc.AdminKycPackAsync(caregiverId, ct));
    [HttpPost("admin/kyc/{caregiverId:int}")]
    [Authorize(Roles = AppRoles.KycDesk)]
    public async Task<IActionResult> Kyc(int caregiverId, KycDecisionRequest req, CancellationToken ct)
    {
        await kyc.SetKycAsync(caregiverId, req, ct);
        return Ok();
    }
    [HttpPost("admin/kyc/{caregiverId:int}/checks")]
    [Authorize(Roles = AppRoles.KycDesk)]
    public async Task<ActionResult<List<ReviewerCheckDto>>> CaregiverCheck(int caregiverId, ReviewerCheckRequest req, CancellationToken ct)
        => Ok(await kyc.SaveCaregiverCheckAsync(caregiverId, req, ct));
    [HttpGet("me/kyc")]
    [Authorize(Roles = AppRoles.Caregiver)]
    public async Task<ActionResult<MyKycDto>> MyKyc(CancellationToken ct) => Ok(await kyc.MyKycAsync(ct));
    [HttpPost("me/kyc")]
    [Authorize(Roles = AppRoles.Caregiver)]
    [RequestSizeLimit(5_000_000)]
    public async Task<IActionResult> UploadKyc(IFormFile file, [FromForm] string kind, CancellationToken ct)
    {
        if (file is null || file.Length == 0) return BadRequest(new { error = "Choose a photo." });
        await using var stream = file.OpenReadStream();
        await kyc.UploadKycDocumentAsync(kind, stream, file.ContentType ?? "image/jpeg", ct);
        return Ok();
    }
    [HttpPost("me/aadhaar-offline")]
    [EnableRateLimiting("offline-kyc")]
    [Authorize(Roles = $"{AppRoles.Caregiver},{AppRoles.Elder},{AppRoles.AgencyAdmin},{AppRoles.HospitalCoordinator}")]
    [RequestSizeLimit(1_000_000)]
    public async Task<ActionResult<AadhaarCheckDto>> OfflineAadhaar(IFormFile file, [FromForm] string? shareCode, CancellationToken ct)
    {
        if (file is null || file.Length == 0) return BadRequest(new { error = "Choose the UIDAI offline eKYC file." });
        if (file.Length > 1_000_000) return BadRequest(new { error = "File is too large." });
        using var copy = new MemoryStream();
        await file.CopyToAsync(copy, ct);
        return Ok(await kyc.SubmitOfflineKycAsync(copy.ToArray(), shareCode, ct));
    }
    [HttpPost("me/kyc/education")]
    [Authorize(Roles = AppRoles.Caregiver)]
    [RequestSizeLimit(5_000_000)]
    public async Task<IActionResult> AddEducation(IFormFile file, [FromForm] string qualification, [FromForm] string institute, [FromForm] int year, CancellationToken ct)
    {
        if (file is null || file.Length == 0) return BadRequest(new { error = "Choose the certificate photo." });
        await using var stream = file.OpenReadStream();
        await kyc.AddEducationAsync(qualification, institute, year, stream, ct);
        return Ok();
    }
    [HttpPost("me/kyc/education/{id:int}/confirm")]
    [Authorize(Roles = AppRoles.Caregiver)]
    public async Task<IActionResult> ConfirmEducation(int id, CancellationToken ct)
    {
        await kyc.ConfirmEducationAsync(id, ct);
        return Ok();
    }
    [HttpPost("me/kyc/experience")]
    [Authorize(Roles = AppRoles.Caregiver)]
    [RequestSizeLimit(5_000_000)]
    public async Task<IActionResult> AddExperience(IFormFile file, [FromForm] string employer, [FromForm] string roleTitle, [FromForm] DateTime startedOn, [FromForm] DateTime? endedOn, CancellationToken ct)
    {
        if (file is null || file.Length == 0) return BadRequest(new { error = "Choose the supporting document." });
        await using var stream = file.OpenReadStream();
        await kyc.AddExperienceAsync(employer, roleTitle, startedOn, endedOn, stream, ct);
        return Ok();
    }
    [HttpPost("me/kyc/experience/{id:int}/confirm")]
    [Authorize(Roles = AppRoles.Caregiver)]
    public async Task<IActionResult> ConfirmExperience(int id, CancellationToken ct)
    {
        await kyc.ConfirmExperienceAsync(id, ct);
        return Ok();
    }
    [HttpPost("me/kyc/fresher")]
    [Authorize(Roles = AppRoles.Caregiver)]
    public async Task<IActionResult> Fresher(FresherRequest req, CancellationToken ct)
    {
        await kyc.SetFresherAsync(req.IsFresher, ct);
        return Ok();
    }
    [HttpPost("me/practice-licence")]
    [Authorize(Roles = AppRoles.Caregiver)]
    public async Task<IActionResult> PracticeLicence(PracticeLicenceRequest req, CancellationToken ct)
    {
        await kyc.UpdatePracticeLicenceAsync(req, ct);
        return Ok();
    }
    [HttpPost("me/org-licence")]
    [Authorize(Roles = $"{AppRoles.AgencyAdmin},{AppRoles.HospitalCoordinator}")]
    public async Task<ActionResult<OrgKycPackDto>> OrgLicence(OrgLicenceRequest req, CancellationToken ct)
        => Ok(await kyc.UpdateOrgLicenceAsync(req, ct));
    [HttpPost("me/org-profile")]
    [Authorize(Roles = $"{AppRoles.AgencyAdmin},{AppRoles.HospitalCoordinator}")]
    public async Task<ActionResult<OrgKycPackDto>> OrgProfile(OrgProfileRequest req, CancellationToken ct)
        => Ok(await kyc.UpdateOrgProfileAsync(req, ct));
    [HttpPost("me/org-authorised-person")]
    [Authorize(Roles = $"{AppRoles.AgencyAdmin},{AppRoles.HospitalCoordinator}")]
    public async Task<ActionResult<OrgKycPackDto>> OrgAuthorisedPerson(OrgAuthorisedPersonRequest req, CancellationToken ct)
        => Ok(await kyc.UpdateOrgAuthorisedPersonAsync(req, ct));
    [HttpPost("me/org-kyc/submit")]
    [Authorize(Roles = $"{AppRoles.AgencyAdmin},{AppRoles.HospitalCoordinator}")]
    public async Task<ActionResult<OrgKycPackDto>> SubmitOrgKyc(CancellationToken ct)
        => Ok(await kyc.SubmitOrgKycAsync(ct));
    [HttpGet("kyc-docs/{id:int}")]
    [Authorize]
    public async Task<IActionResult> KycDoc(int id, [FromQuery] bool download, CancellationToken ct)
    {
        var (content, type, fileName) = await kyc.OpenKycDocumentAsync(id, ct);
        return SafeFiles.Result(this, content, type, fileName, download);
    }
    [HttpPost("admin/users")]
    [Authorize(Roles = AppRoles.SupportDesk)]
    public async Task<IActionResult> Disable(DisableUserRequest req, CancellationToken ct)
    {
        await kyc.DisableAsync(req.UserId, req.IsActive, ct);
        return Ok();
    }
    [HttpGet("admin/users")]
    [Authorize(Roles = AppRoles.SupportDesk)]
    public async Task<ActionResult<List<AdminUserDto>>> Users(CancellationToken ct) => Ok(await kyc.AdminUsersAsync(ct));
    [HttpGet("admin/orgs")]
    [Authorize(Roles = $"{AppRoles.KycDesk},{AppRoles.PlatformSupport}")]
    public async Task<ActionResult<List<OrgKycQueueDto>>> OrgQueue([FromQuery] int skip = 0, [FromQuery] int take = 50, CancellationToken ct = default) => Ok(await kyc.OrgKycQueueAsync(skip, take, ct));
    [HttpGet("admin/orgs/{kind}/{id:int}")]
    [Authorize(Roles = AppRoles.KycDesk)]
    public async Task<ActionResult<OrgKycPackDto>> OrgPack(string kind, int id, CancellationToken ct) => Ok(await kyc.OrgKycPackAsync(kind, id, ct));
    [HttpPost("admin/orgs/{kind}/{id:int}")]
    [Authorize(Roles = AppRoles.KycDesk)]
    public async Task<IActionResult> OrgDecide(string kind, int id, KycDecisionRequest req, CancellationToken ct)
    {
        await kyc.SetOrgKycAsync(kind, id, req, ct);
        return Ok();
    }
    [HttpPost("admin/orgs/{kind}/{id:int}/checks")]
    [Authorize(Roles = AppRoles.KycDesk)]
    public async Task<ActionResult<List<ReviewerCheckDto>>> OrgCheck(string kind, int id, ReviewerCheckRequest req, CancellationToken ct)
        => Ok(await kyc.SaveOrgCheckAsync(kind, id, req, ct));
    [HttpGet("me/org-kyc")]
    [Authorize(Roles = $"{AppRoles.AgencyAdmin},{AppRoles.HospitalCoordinator}")]
    public async Task<ActionResult<OrgKycPackDto>> MyOrgKyc(CancellationToken ct) => Ok(await kyc.MyOrgKycAsync(ct));
    [HttpPost("me/org-kyc/{id:int}/confirm")]
    [Authorize(Roles = $"{AppRoles.AgencyAdmin},{AppRoles.HospitalCoordinator}")]
    public async Task<IActionResult> ConfirmOrgKyc(int id, CancellationToken ct)
    {
        await kyc.ConfirmOrgDocumentAsync(id, ct);
        return Ok();
    }
    [HttpPost("me/org-kyc")]
    [Authorize(Roles = $"{AppRoles.AgencyAdmin},{AppRoles.HospitalCoordinator}")]
    [RequestSizeLimit(5_000_000)]
    public async Task<IActionResult> UploadOrgKyc(IFormFile file, [FromForm] string kind, CancellationToken ct)
    {
        if (file is null || file.Length == 0) return BadRequest(new { error = "Choose a photo." });
        await using var stream = file.OpenReadStream();
        await kyc.UploadOrgDocumentAsync(kind, stream, file.ContentType ?? "image/jpeg", ct);
        return Ok();
    }
    [HttpGet("org-docs/{id:int}")]
    [Authorize]
    public async Task<IActionResult> OrgDoc(int id, [FromQuery] bool download, CancellationToken ct)
    {
        var (content, type, fileName) = await kyc.OpenOrgDocumentAsync(id, ct);
        return SafeFiles.Result(this, content, type, fileName, download);
    }
    [HttpPost("me/delete")]
    [Authorize]
    public async Task<IActionResult> DeleteMe(CancellationToken ct)
    {
        await kyc.DeleteMyAccountAsync(ct);
        return Ok();
    }
    [HttpPost("me/tickets")]
    [Authorize]
    public async Task<ActionResult<DeskTicketDto>> OpenTicket(DeskTicketRequest req, CancellationToken ct) => Ok(await kyc.OpenTicketAsync(req, ct));
    [HttpGet("admin/tickets")]
    [Authorize(Roles = AppRoles.SupportDesk)]
    public async Task<ActionResult<List<DeskTicketDto>>> Tickets(CancellationToken ct) => Ok(await kyc.TicketsAsync(ct));
    [HttpPost("admin/tickets/{id:int}")]
    [Authorize(Roles = AppRoles.SupportDesk)]
    public async Task<IActionResult> AckTicket(int id, [FromQuery] bool close, CancellationToken ct)
    {
        await kyc.AckTicketAsync(id, close, ct);
        return Ok();
    }
    [HttpPost("admin/orgs/suspend")]
    [Authorize(Roles = AppRoles.SupportDesk)]
    public async Task<IActionResult> Suspend(OrgSuspendRequest req, CancellationToken ct)
    {
        await kyc.SuspendOrgAsync(req, ct);
        return Ok();
    }
    [HttpGet("admin/audit")]
    [Authorize(Roles = AppRoles.SupportDesk)]
    public async Task<IActionResult> Audit(CancellationToken ct) => Ok(await kyc.AuditListAsync(ct));
    [HttpGet("admin/launch-check")]
    [Authorize(Roles = AppRoles.PlatformAdmin)]
    public async Task<ActionResult<LaunchCheckDto>> LaunchCheck(CancellationToken ct) => Ok(await launch.RunAsync(ct));
    [HttpPost("me/id-photo")]
    [Authorize(Roles = AppRoles.Caregiver)]
    [RequestSizeLimit(5_000_000)]
    public async Task<IActionResult> IdPhoto(IFormFile file, CancellationToken ct)
    {
        if (file is null || file.Length == 0) return BadRequest(new { error = "Choose a photo." });
        await using var stream = file.OpenReadStream();
        await kyc.UploadIdPhotoAsync(stream, file.ContentType ?? "image/jpeg", ct);
        return Ok();
    }

}
