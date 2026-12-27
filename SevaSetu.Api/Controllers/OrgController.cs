using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SevaSetu.Application.Dtos;
using SevaSetu.Application.Services;
using SevaSetu.Domain;

namespace SevaSetu.Api.Controllers;

[ApiController]
[Route("api/v1/org")]
[Authorize(Roles = $"{AppRoles.AgencyAdmin},{AppRoles.HospitalCoordinator}")]
public class OrgController(CareOrgService org) : ControllerBase
{
    [HttpGet("staff")]
    public async Task<ActionResult<List<StaffDto>>> Staff(CancellationToken ct) => Ok(await org.StaffAsync(ct));

    [HttpPost("staff")]
    public async Task<ActionResult<OrgStaffCreatedDto>> AddStaff(RegisterCaregiverRequest req, CancellationToken ct)
        => Ok(await org.AddStaffAsync(req, ct));

    [HttpGet("kyc")]
    public async Task<ActionResult<List<AdminKycQueueDto>>> Kyc(CancellationToken ct) => Ok(await org.KycQueueAsync(ct));

    [HttpGet("kyc/{id:int}")]
    public async Task<ActionResult<AdminKycPackDto>> KycPack(int id, CancellationToken ct) => Ok(await org.KycPackAsync(id, ct));

    [HttpPost("kyc/{id:int}")]
    public async Task<IActionResult> Decide(int id, KycDecisionRequest req, CancellationToken ct)
    {
        await org.SetKycAsync(id, req, ct);
        return Ok();
    }

    [HttpPost("kyc/{id:int}/checks")]
    public async Task<ActionResult<List<ReviewerCheckDto>>> KycCheck(int id, ReviewerCheckRequest req, CancellationToken ct)
        => Ok(await org.SaveKycCheckAsync(id, req, ct));

    [HttpPost("staff/{id:int}/kyc")]
    [RequestSizeLimit(5_000_000)]
    public async Task<IActionResult> UploadStaffKyc(int id, IFormFile file, [FromForm] string kind, CancellationToken ct)
    {
        if (file is null || file.Length == 0) return BadRequest(new { error = "Choose a photo." });
        await using var stream = file.OpenReadStream();
        await org.UploadStaffKycAsync(id, kind, stream, ct);
        return Ok();
    }

    [HttpPost("staff/{id:int}/kyc/education")]
    [RequestSizeLimit(5_000_000)]
    public async Task<IActionResult> StaffEducation(int id, IFormFile file, [FromForm] string qualification, [FromForm] string institute, [FromForm] int year, CancellationToken ct)
    {
        if (file is null || file.Length == 0) return BadRequest(new { error = "Choose the certificate photo." });
        await using var stream = file.OpenReadStream();
        await org.AddStaffEducationAsync(id, qualification, institute, year, stream, ct);
        return Ok();
    }

    [HttpPost("staff/{id:int}/kyc/education/{eduId:int}/confirm")]
    public async Task<IActionResult> ConfirmStaffEducation(int id, int eduId, CancellationToken ct)
    {
        await org.ConfirmStaffEducationAsync(id, eduId, ct);
        return Ok();
    }

    [HttpPost("staff/{id:int}/kyc/experience")]
    [RequestSizeLimit(5_000_000)]
    public async Task<IActionResult> StaffExperience(int id, IFormFile file, [FromForm] string employer, [FromForm] string roleTitle, [FromForm] DateTime startedOn, [FromForm] DateTime? endedOn, CancellationToken ct)
    {
        if (file is null || file.Length == 0) return BadRequest(new { error = "Choose the supporting document." });
        await using var stream = file.OpenReadStream();
        await org.AddStaffExperienceAsync(id, employer, roleTitle, startedOn, endedOn, stream, ct);
        return Ok();
    }

    [HttpPost("staff/{id:int}/kyc/experience/{expId:int}/confirm")]
    public async Task<IActionResult> ConfirmStaffExperience(int id, int expId, CancellationToken ct)
    {
        await org.ConfirmStaffExperienceAsync(id, expId, ct);
        return Ok();
    }

    [HttpPost("staff/{id:int}/kyc/fresher")]
    public async Task<IActionResult> StaffFresher(int id, FresherRequest req, CancellationToken ct)
    {
        await org.SetStaffFresherAsync(id, req.IsFresher, ct);
        return Ok();
    }

    [HttpPost("staff/{id:int}/practice-licence")]
    public async Task<IActionResult> StaffLicence(int id, PracticeLicenceRequest req, CancellationToken ct)
    {
        await org.UpdateStaffLicenceAsync(id, req, ct);
        return Ok();
    }

    [HttpPost("staff/{id:int}/aadhaar-offline")]
    [EnableRateLimiting("offline-kyc")]
    [RequestSizeLimit(1_000_000)]
    public async Task<ActionResult<AadhaarCheckDto>> StaffOffline(int id, IFormFile file, [FromForm] string? shareCode, CancellationToken ct)
    {
        if (file is null || file.Length == 0) return BadRequest(new { error = "Choose the UIDAI offline eKYC file." });
        if (file.Length > 1_000_000) return BadRequest(new { error = "File is too large." });
        using var copy = new MemoryStream();
        await file.CopyToAsync(copy, ct);
        return Ok(await org.SubmitStaffOfflineKycAsync(id, copy.ToArray(), shareCode, ct));
    }

    [HttpGet("elders")]
    public async Task<ActionResult<List<OrgElderPickDto>>> Elders([FromQuery] string? q, CancellationToken ct)
        => Ok(await org.SearchEldersAsync(q, ct));

    [HttpGet("families")]
    public async Task<ActionResult<List<OrgFamilyPickDto>>> Families([FromQuery] string? q, CancellationToken ct)
        => Ok(await org.SearchFamiliesAsync(q, ct));

    [HttpPost("assign")]
    public async Task<IActionResult> Assign(OrgAssignRequest req, CancellationToken ct)
    {
        await org.AssignAsync(req, ct);
        return Ok();
    }

    [HttpGet("visits")]
    public async Task<ActionResult<List<OrgVisitDto>>> Visits(
        [FromQuery] int? caregiverId,
        [FromQuery] int? elderId,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] VisitStatus? status,
        CancellationToken ct)
        => Ok(await org.VisitsAsync(caregiverId, elderId, from, to, status, ct));

    [HttpGet("feedback")]
    public async Task<ActionResult<List<OrgFeedbackDto>>> Feedback([FromQuery] int? caregiverId, [FromQuery] string? q, CancellationToken ct)
        => Ok(await org.FeedbackAsync(caregiverId, q, ct));

    [HttpGet("ops")]
    public async Task<IActionResult> Ops(CancellationToken ct) => Ok(await org.OpsAsync(ct));
    [HttpPut("ops")]
    public async Task<IActionResult> SaveOps(OrgOpsRequest req, CancellationToken ct)
    {
        await org.SaveOpsAsync(req, ct);
        return Ok();
    }
    [HttpGet("hour-warning")]
    public async Task<IActionResult> HourWarning([FromQuery] int caregiverId, [FromQuery] DateTime start, [FromQuery] DateTime end, CancellationToken ct)
        => Ok(new { warning = await org.HourWarningAsync(caregiverId, start, end, ct) });

    [HttpGet("invoices")]
    public async Task<ActionResult<List<InvoiceDto>>> Invoices([FromQuery] string? q, [FromQuery] PaymentStatus? paymentStatus, [FromQuery] int? elderId, CancellationToken ct)
        => Ok(await org.InvoicesAsync(q, paymentStatus, elderId, ct));
}
