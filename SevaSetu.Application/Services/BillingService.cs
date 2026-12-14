using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SevaSetu.Application.Common;
using SevaSetu.Application.Dtos;

namespace SevaSetu.Application.Services;

public class BillingService
{
    private readonly IBillingStore _db;
    private readonly CareAccess _access;

    public BillingService(IBillingStore db, CareAccess access)
    {
        _db = db;
        _access = access;
    }

    public async Task<InvoiceDto> IssueInvoiceAsync(int episodeId, IssueInvoiceRequest req, CancellationToken ct)
    {
        var episode = await _access.EnsureEpisodeAccessAsync(episodeId, ct);
        decimal rate;
        int? caregiverId = null;
        int? agencyId = episode.AgencyId;
        bool gst; bool inter; string? gstin; string? legal; string? pan; string sac; string prefix; decimal cgst, sgst, igst; int? posId;
        if (agencyId is int aid)
        {
            var agency = await _db.Agencies.FirstAsync(a => a.Id == aid, ct);
            rate = req.LiveIn ? agency.LiveInDayRate : agency.HourlyRate;
            gst = agency.GstEnabled; gstin = agency.Gstin; legal = agency.LegalName; sac = agency.Sac;
            pan = agency.Pan; prefix = agency.InvoicePrefix; inter = agency.InterState;
            cgst = agency.CgstPercent; sgst = agency.SgstPercent; igst = agency.IgstPercent;
            posId = agency.PlaceOfSupplyStateId ?? agency.StateId;
        }
        else
        {
            var assign = await _db.Assignments.Include(a => a.Caregiver).FirstOrDefaultAsync(a => a.EpisodeId == episodeId && a.Active, ct)
                ?? throw new AppException("No caregiver assigned.");
            var cg = assign.Caregiver;
            caregiverId = cg.Id;
            rate = req.LiveIn ? cg.LiveInDayRate : cg.HourlyRate;
            gst = cg.GstEnabled; gstin = cg.Gstin; legal = cg.LegalName; sac = cg.Sac;
            pan = cg.Pan; prefix = cg.InvoicePrefix; inter = cg.InterState;
            cgst = cg.CgstPercent; sgst = cg.SgstPercent; igst = cg.IgstPercent;
            posId = cg.PlaceOfSupplyStateId ?? cg.StateId;
        }
        var place = posId is int sid
            ? await _db.States.Where(s => s.Id == sid).Select(s => s.Name).FirstOrDefaultAsync(ct)
            : null;
        var sub = Math.Round(req.HoursOrDays * rate, 2);
        var taxPct = gst ? (igst > 0 ? igst : cgst + sgst) : 0;
        var tax = Math.Round(sub * taxPct / 100m, 2);
        var inv = new Invoice
        {
            EpisodeId = episodeId, CaregiverId = caregiverId, AgencyId = agencyId,
            PeriodStart = req.PeriodStart, PeriodEnd = req.PeriodEnd, HoursOrDays = req.HoursOrDays,
            RateSnapshot = rate, SubTotal = sub, Tax = tax, Total = sub + tax,
            GstEnabledSnapshot = gst, GstinSnapshot = gstin, LegalNameSnapshot = legal, SacSnapshot = sac,
            CgstSnapshot = cgst, SgstSnapshot = sgst, IgstSnapshot = igst,
            PanSnapshot = pan, InterStateSnapshot = inter, PlaceOfSupplySnapshot = place
        };
        _db.Invoices.Add(inv);
        await _db.SaveChangesAsync(ct);
        inv.Number = $"{LookupService.InvoicePrefix(prefix)}-{IndiaTime.Today:yyyy}-{inv.Id:0000}";
        await _db.SaveChangesAsync(ct);
        return CareAccess.MapInvoice(inv);
    }

    public async Task PayInvoiceAsync(int id, PaymentMode mode, CancellationToken ct)
    {
        var inv = await _db.Invoices.Include(i => i.Episode).ThenInclude(e => e.Elder).FirstOrDefaultAsync(i => i.Id == id, ct)
            ?? throw new AppException("Invoice not found.", 404);
        await _access.EnsureEpisodeAccessAsync(inv.EpisodeId, ct);
        inv.PaymentStatus = PaymentStatus.Paid;
        inv.PaymentMode = mode;
        await _db.SaveChangesAsync(ct);
    }

    public async Task<List<InvoiceDto>> InvoicesAsync(int? episodeId, CancellationToken ct)
    {
        var q = _db.Invoices.Include(i => i.Episode).ThenInclude(e => e.Elder).ThenInclude(e => e.Family).ThenInclude(f => f.User).AsQueryable();
        if (episodeId is int eid)
        {
            await _access.EnsureEpisodeAccessAsync(eid, ct);
            q = q.Where(i => i.EpisodeId == eid);
        }
        else if (_access.Current.Role == AppRoles.Family)
        {
            var family = await _access.RequireFamilyAsync(ct);
            q = q.Where(i => i.Episode.Elder.FamilyId == family.Id);
        }
        return await q.OrderByDescending(i => i.Id).Take(50)
            .Select(i => new InvoiceDto(i.Id, i.Number, i.Total, i.Tax, i.PaymentStatus, i.PaymentMode, i.GstEnabledSnapshot, i.IssuedAt, i.IsCommission, i.Episode.Elder.FullName, i.Episode.Elder.Family.User.FullName))
            .ToListAsync(ct);
    }

    public async Task<string> InvoiceHtmlAsync(int id, CancellationToken ct)
    {
        var inv = await _db.Invoices.Include(i => i.Episode).ThenInclude(e => e.Elder).ThenInclude(e => e.Family).ThenInclude(f => f.User)
            .FirstOrDefaultAsync(i => i.Id == id, ct) ?? throw new AppException("Invoice not found.", 404);
        await _access.EnsureEpisodeAccessAsync(inv.EpisodeId, ct);
        var culture = System.Globalization.CultureInfo.GetCultureInfo("en-IN");
        var taxNote = inv.GstEnabledSnapshot
            ? $"GSTIN {inv.GstinSnapshot} · PAN {inv.PanSnapshot} · SAC {inv.SacSnapshot} · {(inv.InterStateSnapshot ? "IGST" : "CGST+SGST")} {inv.Tax.ToString("N2", culture)} · Place of supply {inv.PlaceOfSupplySnapshot}"
            : "Bill of supply. AaoSaharaBane home-care fee. GST is not charged on this bill.";
        var payment = inv.PaymentStatus == PaymentStatus.Paid
            ? $"Paid · {(inv.PaymentMode == PaymentMode.Upi ? "UPI" : "Cash")}"
            : "Unpaid";
        return $"<!DOCTYPE html><html><head><meta charset=\"utf-8\"/><title>{inv.Number}</title></head><body>" +
               $"<h1>AaoSaharaBane {(inv.GstEnabledSnapshot ? "TAX INVOICE" : "BILL OF SUPPLY")}</h1>" +
               $"<p>{taxNote}</p><p>{inv.Number} · {payment}</p>" +
               $"<p>Bill to: {inv.Episode.Elder.Family.User.FullName} · Elder: {inv.Episode.Elder.FullName}</p>" +
               $"<p>From: {inv.LegalNameSnapshot ?? "AaoSaharaBane caregiver"}</p>" +
               $"<p>Qty {inv.HoursOrDays} × ₹{inv.RateSnapshot.ToString("N2", culture)} = ₹{inv.SubTotal.ToString("N2", culture)}</p>" +
               $"<p>Total ₹{inv.Total.ToString("N2", culture)}</p></body></html>";
    }

    public async Task IssueCommissionAsync(int invoiceId, CancellationToken ct)
    {
        _access.RequireAdmin();
        var inv = await _db.Invoices.FirstOrDefaultAsync(i => i.Id == invoiceId, ct) ?? throw new AppException("Invoice not found.", 404);
        if (inv.IsCommission) throw new AppException("Already a commission bill.");
        var commission = Math.Round(inv.SubTotal * 0.10m, 2);
        var row = new Invoice
        {
            EpisodeId = inv.EpisodeId, AgencyId = inv.AgencyId, CaregiverId = inv.CaregiverId,
            PeriodStart = inv.PeriodStart, PeriodEnd = inv.PeriodEnd, HoursOrDays = 1,
            RateSnapshot = commission, SubTotal = commission, Tax = 0, Total = commission,
            GstEnabledSnapshot = false, IsCommission = true, Number = $"SS-C-{inv.Id}"
        };
        _db.Invoices.Add(row);
        await _db.SaveChangesAsync(ct);
    }

    public async Task SetGstAsync(GstSettingsRequest req, CancellationToken ct)
    {
        var gstin = req.GstEnabled ? LookupService.RequireGstin(req.Gstin) : LookupService.OptionalGstin(req.Gstin);
        var pan = req.GstEnabled ? LookupService.RequirePan(req.Pan) : LookupService.OptionalPan(req.Pan);
        var sac = LookupService.RequireSac(string.IsNullOrWhiteSpace(req.Sac) ? "9993" : req.Sac);
        var prefix = LookupService.InvoicePrefix(req.InvoicePrefix);
        var rate = req.GstRatePercent > 0 ? req.GstRatePercent : req.CgstPercent + req.SgstPercent + req.IgstPercent;
        if (rate <= 0) rate = 18;
        var split = LookupService.SplitGst(req.GstEnabled, req.InterState, rate);
        if (req.GstEnabled && req.PlaceOfSupplyStateId is null)
            throw new AppException("Choose place of supply (state).");
        if (req.PlaceOfSupplyStateId is int sid && !await _db.States.AnyAsync(s => s.Id == sid, ct))
            throw new AppException("Place of supply is not a valid state.");

        if (_access.Current.Role == AppRoles.AgencyAdmin)
        {
            var agency = await _access.RequireAgencyAsync(ct);
            agency.GstEnabled = req.GstEnabled;
            agency.Gstin = gstin;
            agency.LegalName = req.LegalName;
            agency.Address = req.Address;
            agency.Pan = pan;
            agency.Sac = sac;
            agency.InterState = req.InterState;
            agency.CgstPercent = split.Cgst;
            agency.SgstPercent = split.Sgst;
            agency.IgstPercent = split.Igst;
            agency.PlaceOfSupplyStateId = req.PlaceOfSupplyStateId;
            agency.InvoicePrefix = prefix;
        }
        else
        {
            var cg = await _access.RequireCaregiverAsync(ct);
            cg.GstEnabled = req.GstEnabled;
            cg.Gstin = gstin;
            cg.LegalName = req.LegalName;
            cg.Address = req.Address;
            cg.Pan = pan;
            cg.Sac = sac;
            cg.InterState = req.InterState;
            cg.CgstPercent = split.Cgst;
            cg.SgstPercent = split.Sgst;
            cg.IgstPercent = split.Igst;
            cg.PlaceOfSupplyStateId = req.PlaceOfSupplyStateId;
            cg.InvoicePrefix = prefix;
        }
        await _db.SaveChangesAsync(ct);
    }

    public async Task<GstSettingsRequest> GetGstAsync(CancellationToken ct)
    {
        if (_access.Current.Role == AppRoles.AgencyAdmin)
        {
            var agency = await _access.RequireAgencyAsync(ct);
            return MapGst(agency.GstEnabled, agency.Gstin, agency.LegalName, agency.Address, agency.Pan, agency.Sac,
                agency.InterState, agency.CgstPercent, agency.SgstPercent, agency.IgstPercent,
                agency.PlaceOfSupplyStateId ?? agency.StateId, agency.InvoicePrefix);
        }
        var cg = await _access.RequireCaregiverAsync(ct);
        return MapGst(cg.GstEnabled, cg.Gstin, cg.LegalName, cg.Address, cg.Pan, cg.Sac,
            cg.InterState, cg.CgstPercent, cg.SgstPercent, cg.IgstPercent,
            cg.PlaceOfSupplyStateId ?? cg.StateId, cg.InvoicePrefix);
    }

    private static GstSettingsRequest MapGst(
        bool enabled, string? gstin, string? legal, string? address, string? pan, string sac,
        bool inter, decimal cgst, decimal sgst, decimal igst, int? placeId, string prefix)
    {
        inter = inter || (igst > 0 && cgst == 0);
        var rate = inter ? igst : cgst + sgst;
        if (rate <= 0) rate = 18;
        return new GstSettingsRequest(enabled, gstin, legal, address, pan, sac, inter, rate, placeId, prefix, cgst, sgst, igst);
    }
}
