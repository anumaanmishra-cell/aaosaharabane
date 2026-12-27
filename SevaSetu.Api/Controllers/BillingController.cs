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
    [HttpGet("family/quote")]
    [Authorize(Roles = AppRoles.Family)]
    public async Task<ActionResult<BookingQuoteDto>> Quote([FromQuery] int? caregiverId, [FromQuery] int? agencyId, [FromQuery] CareMode mode, [FromQuery] decimal hoursOrDays, CancellationToken ct)
        => Ok(await billing.QuoteAsync(caregiverId, agencyId, mode, hoursOrDays, ct));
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
    [HttpGet("me/charges")]
    [Authorize(Roles = $"{AppRoles.Caregiver},{AppRoles.AgencyAdmin}")]
    public async Task<ActionResult<ChargesDto>> Charges(CancellationToken ct) => Ok(await billing.GetChargesAsync(ct));
    [HttpPut("me/charges")]
    [Authorize(Roles = $"{AppRoles.Caregiver},{AppRoles.AgencyAdmin}")]
    public async Task<ActionResult<ChargesDto>> SetCharges(ChargesRequest req, CancellationToken ct) => Ok(await billing.SetChargesAsync(req, ct));
    [HttpGet("me/org-cut")]
    [Authorize(Roles = $"{AppRoles.AgencyAdmin},{AppRoles.HospitalCoordinator}")]
    public async Task<ActionResult<OrgCutDto>> OrgCut(CancellationToken ct) => Ok(await billing.GetOrgCutAsync(ct));
    [HttpPut("me/org-cut")]
    [Authorize(Roles = $"{AppRoles.AgencyAdmin},{AppRoles.HospitalCoordinator}")]
    public async Task<ActionResult<OrgCutDto>> SetOrgCut(OrgCutRequest req, CancellationToken ct) => Ok(await billing.SetOrgCutAsync(req, ct));
    [HttpGet("me/payment-details")]
    [Authorize(Roles = $"{AppRoles.Caregiver},{AppRoles.AgencyAdmin},{AppRoles.HospitalCoordinator}")]
    public async Task<ActionResult<PaymentDetailsDto>> PaymentDetails(CancellationToken ct) => Ok(await billing.GetPaymentDetailsAsync(ct));
    [HttpPut("me/payment-details")]
    [Authorize(Roles = $"{AppRoles.Caregiver},{AppRoles.AgencyAdmin},{AppRoles.HospitalCoordinator}")]
    public async Task<ActionResult<PaymentDetailsDto>> SetPaymentDetails(PaymentDetailsRequest req, CancellationToken ct) => Ok(await billing.SetPaymentDetailsAsync(req, ct));
    [HttpPost("me/payment-qr")]
    [Authorize(Roles = $"{AppRoles.Caregiver},{AppRoles.AgencyAdmin},{AppRoles.HospitalCoordinator}")]
    [RequestSizeLimit(2_000_000)]
    public async Task<IActionResult> PaymentQr(IFormFile file, CancellationToken ct)
    {
        if (file is null || file.Length == 0 || file.Length > 1_000_000) return BadRequest(new { error = "Upload a JPEG, PNG, or WebP image under 1 MB." });
        await using var stream = file.OpenReadStream();
        await billing.SavePaymentQrAsync(stream, ct);
        return Ok();
    }
    [HttpGet("me/payment-qr")]
    [Authorize(Roles = $"{AppRoles.Caregiver},{AppRoles.AgencyAdmin},{AppRoles.HospitalCoordinator}")]
    public async Task<IActionResult> MyPaymentQr(CancellationToken ct)
    {
        var (content, type) = await billing.OpenMyPaymentQrAsync(ct);
        return SafeFiles.Result(this, content, type, SafeFiles.NameFor(type, "payment-qr"), false);
    }
    [HttpGet("invoices/{id:int}/payment-qr")]
    [Authorize]
    public async Task<IActionResult> InvoicePaymentQr(int id, CancellationToken ct)
    {
        var (content, type) = await billing.OpenInvoicePaymentQrAsync(id, ct);
        return SafeFiles.Result(this, content, type, SafeFiles.NameFor(type, $"payment-qr-{id}"), false);
    }
    [HttpPut("me/gst")]
    [Authorize(Roles = $"{AppRoles.AgencyAdmin},{AppRoles.Caregiver},{AppRoles.HospitalCoordinator}")]
    public async Task<IActionResult> Gst(GstSettingsRequest req, CancellationToken ct)
    {
        await billing.SetGstAsync(req, ct);
        return Ok();
    }
    [HttpGet("me/gst")]
    [Authorize(Roles = $"{AppRoles.AgencyAdmin},{AppRoles.Caregiver},{AppRoles.HospitalCoordinator}")]
    public async Task<ActionResult<GstSettingsRequest>> GetGst(CancellationToken ct) => Ok(await billing.GetGstAsync(ct));

}
