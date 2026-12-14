using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SevaSetu.Application.Dtos;
using SevaSetu.Application.Services;
using SevaSetu.Domain;

namespace SevaSetu.Api.Controllers;

[ApiController]
[Route("api/v1")]
public class BillingController(BillingService billing) : ControllerBase
{
    [HttpPost("episodes/{id:int}/invoices")]
    [Authorize]
    public async Task<ActionResult<InvoiceDto>> Invoice(int id, IssueInvoiceRequest req, CancellationToken ct)
        => Ok(await billing.IssueInvoiceAsync(id, req, ct));
    [HttpGet("invoices")]
    [Authorize]
    public async Task<ActionResult<List<InvoiceDto>>> Invoices([FromQuery] int? episodeId, CancellationToken ct)
        => Ok(await billing.InvoicesAsync(episodeId, ct));
    [HttpGet("invoices/{id:int}/html")]
    [Authorize]
    public async Task<IActionResult> InvoiceHtml(int id, CancellationToken ct)
    {
        var html = await billing.InvoiceHtmlAsync(id, ct);
        return Content(html, "text/html; charset=utf-8");
    }
    [HttpPut("invoices/{id:int}/pay")]
    [Authorize]
    public async Task<IActionResult> Pay(int id, PayInvoiceRequest req, CancellationToken ct)
    {
        await billing.PayInvoiceAsync(id, req.Mode, ct);
        return Ok();
    }
    [HttpPost("invoices/{id:int}/commission")]
    [Authorize(Roles = AppRoles.PlatformAdmin)]
    public async Task<IActionResult> Commission(int id, CancellationToken ct)
    {
        await billing.IssueCommissionAsync(id, ct);
        return Ok();
    }
    [HttpPut("me/gst")]
    [Authorize(Roles = $"{AppRoles.AgencyAdmin},{AppRoles.Caregiver}")]
    public async Task<IActionResult> Gst(GstSettingsRequest req, CancellationToken ct)
    {
        await billing.SetGstAsync(req, ct);
        return Ok();
    }
    [HttpGet("me/gst")]
    [Authorize(Roles = $"{AppRoles.AgencyAdmin},{AppRoles.Caregiver}")]
    public async Task<ActionResult<GstSettingsRequest>> GetGst(CancellationToken ct) => Ok(await billing.GetGstAsync(ct));

}
