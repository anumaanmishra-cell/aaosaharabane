using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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

    [HttpGet("invoices")]
    public async Task<ActionResult<List<InvoiceDto>>> Invoices([FromQuery] string? q, [FromQuery] PaymentStatus? paymentStatus, [FromQuery] int? elderId, CancellationToken ct)
        => Ok(await org.InvoicesAsync(q, paymentStatus, elderId, ct));
}
