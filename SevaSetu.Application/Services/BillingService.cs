using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SevaSetu.Application.Common;
using SevaSetu.Application.Dtos;

namespace SevaSetu.Application.Services;

public class BillingService
{
    public const decimal PlatformPercent = 10m;
    private readonly IBillingStore _db;
    private readonly CareAccess _access;
    private readonly IPhotoStore _photos;

    public BillingService(IBillingStore db, CareAccess access, IPhotoStore photos)
    {
        _db = db;
        _access = access;
        _photos = photos;
    }

    public static void RequireCut(decimal percent)
    {
        if (percent < 10 || percent > 50)
            throw new AppException("The organisation cut must be from 10% to 50%.");
    }

    public static (decimal OrgCutAmount, decimal StaffShare, decimal PlatformFee) SplitBill(decimal subtotal, decimal cutPercent)
    {
        var platform = Math.Round(subtotal * PlatformPercent / 100m, 2);
        var cut = Math.Round(subtotal * cutPercent / 100m, 2);
        return (cut, subtotal - cut, platform);
    }

    public async Task<BookingQuoteDto> QuoteAsync(int? caregiverId, int? agencyId, CareMode mode, decimal hoursOrDays, CancellationToken ct)
    {
        if (hoursOrDays <= 0) throw new AppException("Hours or days must be more than zero.");
        decimal rate;
        string name;
        decimal cutPercent = 0;
        bool gst;
        decimal cgst, sgst, igst;
        if (agencyId is int aid)
        {
            var agency = await _db.Agencies.FirstOrDefaultAsync(a => a.Id == aid && a.KycStatus == KycStatus.Passed, ct)
                ?? throw new AppException("Agency is not available.");
            name = agency.Name;
            rate = mode == CareMode.LiveIn ? agency.LiveInDayRate : agency.HourlyRate;
            cutPercent = agency.StaffCutPercent;
            gst = agency.GstEnabled; cgst = agency.CgstPercent; sgst = agency.SgstPercent; igst = agency.IgstPercent;
        }
        else if (caregiverId is int cid)
        {
            var cg = await _db.Caregivers.Include(c => c.User).FirstOrDefaultAsync(c => c.Id == cid && c.KycStatus == KycStatus.Passed, ct)
                ?? throw new AppException("Caregiver is not available.");
            name = cg.User.FullName;
            rate = mode switch { CareMode.LiveIn => cg.LiveInDayRate, CareMode.TwelveHour => cg.TwelveHourRate, _ => cg.HourlyRate };
            gst = cg.GstEnabled; cgst = cg.CgstPercent; sgst = cg.SgstPercent; igst = cg.IgstPercent;
        }
        else throw new AppException("Choose a caregiver or an agency.");
        if (rate <= 0) throw new AppException("Set a price for this service before booking.");
        var sub = Math.Round(hoursOrDays * rate, 2);
        var taxPct = gst ? (igst > 0 ? igst : cgst + sgst) : 0;
        var tax = Math.Round(sub * taxPct / 100m, 2);
        var split = SplitBill(sub, cutPercent);
        return new BookingQuoteDto(name, mode, hoursOrDays, rate, sub, tax, gst, split.PlatformFee, cutPercent, split.OrgCutAmount, sub + tax,
            "Cancel before the shift starts and no care charge is due. After check-in, the hours already worked are billed. See the refund page.");
    }

    public async Task<InvoiceDto> IssueInvoiceAsync(int episodeId, IssueInvoiceRequest req, CancellationToken ct)
    {
        var episode = await _access.EnsureEpisodeAccessAsync(episodeId, ct);
        var assign = await _db.Assignments.Include(a => a.Caregiver)
            .Where(a => a.EpisodeId == episodeId && a.Active)
            .OrderByDescending(a => a.StartedAt)
            .FirstOrDefaultAsync(ct)
            ?? throw new AppException("Assign a caregiver before issuing a bill.");
        var cg = assign.Caregiver;
        var mode = req.Service ?? (req.LiveIn ? CareMode.LiveIn : CareMode.Hourly);
        var rate = mode switch
        {
            CareMode.LiveIn => cg.LiveInDayRate,
            CareMode.TwelveHour => cg.TwelveHourRate,
            _ => cg.HourlyRate
        };
        if (rate <= 0) throw new AppException("Set a price for this service before issuing a bill.");

        int? caregiverId = cg.Id;
        int? agencyId = null;
        int? hospitalId = null;
        decimal cutPercent = 0;
        bool gst; bool inter; string? gstin; string? legal; string? pan; string sac; string prefix; decimal cgst, sgst, igst; int? posId;
        Payee payee;
        var hospitalCandidate = cg.HospitalOrgId ?? episode.HospitalOrgId;
        var agencyCandidate = cg.AgencyId ?? episode.AgencyId;
        if (hospitalCandidate is int)
        {
            hospitalId = hospitalCandidate;
            var hospital = await _db.Hospitals.FirstAsync(h => h.Id == hospitalId, ct);
            cutPercent = hospital.StaffCutPercent;
            RequireCut(cutPercent);
            gst = hospital.GstEnabled; gstin = hospital.Gstin; legal = hospital.LegalName ?? hospital.Name; sac = hospital.Sac;
            pan = hospital.Pan; prefix = hospital.InvoicePrefix; inter = hospital.InterState;
            cgst = hospital.CgstPercent; sgst = hospital.SgstPercent; igst = hospital.IgstPercent;
            posId = hospital.PlaceOfSupplyStateId ?? hospital.StateId;
            payee = PayeeFrom(hospital.PayeeName ?? hospital.Name, hospital.UpiId, hospital.PaymentNote, hospital.PaymentQrKey);
        }
        else if (agencyCandidate is int)
        {
            agencyId = agencyCandidate;
            var agency = await _db.Agencies.FirstAsync(a => a.Id == agencyId, ct);
            cutPercent = agency.StaffCutPercent;
            RequireCut(cutPercent);
            gst = agency.GstEnabled; gstin = agency.Gstin; legal = agency.LegalName ?? agency.Name; sac = agency.Sac;
            pan = agency.Pan; prefix = agency.InvoicePrefix; inter = agency.InterState;
            cgst = agency.CgstPercent; sgst = agency.SgstPercent; igst = agency.IgstPercent;
            posId = agency.PlaceOfSupplyStateId ?? agency.StateId;
            payee = PayeeFrom(agency.PayeeName ?? agency.Name, agency.UpiId, agency.PaymentNote, agency.PaymentQrKey);
        }
        else
        {
            gst = cg.GstEnabled; gstin = cg.Gstin; legal = cg.LegalName; sac = cg.Sac;
            pan = cg.Pan; prefix = cg.InvoicePrefix; inter = cg.InterState;
            cgst = cg.CgstPercent; sgst = cg.SgstPercent; igst = cg.IgstPercent;
            posId = cg.PlaceOfSupplyStateId ?? cg.StateId;
            payee = PayeeFrom(cg.PayeeName ?? cg.LegalName, cg.UpiId, cg.PaymentNote, cg.PaymentQrKey);
        }
        var place = posId is int sid
            ? await _db.States.Where(s => s.Id == sid).Select(s => s.Name).FirstOrDefaultAsync(ct)
            : null;
        var sub = Math.Round(req.HoursOrDays * rate, 2);
        var taxPct = gst ? (igst > 0 ? igst : cgst + sgst) : 0;
        var tax = Math.Round(sub * taxPct / 100m, 2);
        var split = SplitBill(sub, cutPercent);
        var inv = new Invoice
        {
            EpisodeId = episodeId, CaregiverId = caregiverId, AgencyId = agencyId, HospitalOrgId = hospitalId,
            ServiceMode = mode, OrgCutPercent = cutPercent, OrgCutAmount = split.OrgCutAmount,
            StaffShare = split.StaffShare, PlatformFeeAmount = split.PlatformFee,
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
        await IssueCommissionAsync(inv.Id, ct);
        return WithPayee(CareAccess.MapInvoice(inv), payee);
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
        if (_access.Current.Role == AppRoles.Family)
            q = q.Where(i => !i.IsCommission);
        var rows = await q.OrderByDescending(i => i.Id).Take(50).ToListAsync(ct);
        return await MapWithPayees(rows, ct);
    }

    public async Task<string> InvoiceHtmlAsync(int id, CancellationToken ct)
    {
        var inv = await _db.Invoices.Include(i => i.Episode).ThenInclude(e => e.Elder).ThenInclude(e => e.Family).ThenInclude(f => f.User)
            .FirstOrDefaultAsync(i => i.Id == id, ct) ?? throw new AppException("Invoice not found.", 404);
        await _access.EnsureEpisodeAccessAsync(inv.EpisodeId, ct);
        var culture = System.Globalization.CultureInfo.GetCultureInfo("en-IN");
        var payee = await PayeeForAsync(inv, ct);
        var taxNote = inv.GstEnabledSnapshot
            ? $"GSTIN {H(inv.GstinSnapshot)} · PAN {H(inv.PanSnapshot)} · SAC {H(inv.SacSnapshot)} · {(inv.InterStateSnapshot ? "IGST" : "CGST+SGST")} {inv.Tax.ToString("N2", culture)} · Place of supply {H(inv.PlaceOfSupplySnapshot)}"
            : "Bill of supply. AaoSaharaBane home-care fee. GST is not charged on this bill.";
        var payment = inv.PaymentStatus == PaymentStatus.Paid
            ? $"Paid · {(inv.PaymentMode == PaymentMode.Upi ? "UPI" : "Cash")}"
            : "Unpaid";
        var payLine = string.IsNullOrWhiteSpace(payee.Upi) && string.IsNullOrWhiteSpace(payee.Name)
            ? ""
            : $"<p>Pay {H(payee.Name)}{(string.IsNullOrWhiteSpace(payee.Upi) ? "" : $" · UPI {H(payee.Upi)}")}{(string.IsNullOrWhiteSpace(payee.Note) ? "" : $" · {H(payee.Note)}")}</p>";
        return $"<!DOCTYPE html><html><head><meta charset=\"utf-8\"/><title>{H(inv.Number)}</title></head><body>" +
               $"<h1>AaoSaharaBane {(inv.IsCommission ? "PLATFORM FEE" : inv.GstEnabledSnapshot ? "TAX INVOICE" : "BILL OF SUPPLY")}</h1>" +
               $"<p>{taxNote}</p><p>{H(inv.Number)} · {payment}</p>" +
               $"<p>Bill to: {H(inv.Episode.Elder.Family.User.FullName)} · Elder: {H(inv.Episode.Elder.FullName)}</p>" +
               $"<p>From: {H(inv.LegalNameSnapshot ?? "AaoSaharaBane caregiver")}</p>" +
               $"<p>{H(ServiceLabel(inv.ServiceMode))}: qty {inv.HoursOrDays.ToString("0.##", culture)} × ₹{inv.RateSnapshot.ToString("N2", culture)} = ₹{inv.SubTotal.ToString("N2", culture)}</p>" +
               $"<p>Total ₹{inv.Total.ToString("N2", culture)}</p>{payLine}</body></html>";
    }

    public async Task IssueCommissionAsync(int invoiceId, CancellationToken ct)
    {
        var inv = await _db.Invoices.FirstOrDefaultAsync(i => i.Id == invoiceId, ct) ?? throw new AppException("Invoice not found.", 404);
        if (inv.IsCommission) throw new AppException("Already a commission bill.");
        var number = $"SS-C-{inv.Id}";
        var exists = await _db.Invoices.AnyAsync(i => i.IsCommission && (i.SourceInvoiceId == invoiceId || i.Number == number), ct);
        if (exists) return;
        var commission = inv.PlatformFeeAmount > 0 ? inv.PlatformFeeAmount : Math.Round(inv.SubTotal * PlatformPercent / 100m, 2);
        var row = new Invoice
        {
            EpisodeId = inv.EpisodeId, AgencyId = inv.AgencyId, HospitalOrgId = inv.HospitalOrgId, CaregiverId = inv.CaregiverId,
            SourceInvoiceId = inv.Id, ServiceMode = inv.ServiceMode,
            PeriodStart = inv.PeriodStart, PeriodEnd = inv.PeriodEnd, HoursOrDays = 1,
            RateSnapshot = commission, SubTotal = commission, Tax = 0, Total = commission,
            PlatformFeeAmount = commission,
            GstEnabledSnapshot = false, IsCommission = true, Number = number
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

        if (_access.Current.Role == AppRoles.HospitalCoordinator)
        {
            var hospital = await CurrentHospitalAsync(ct);
            if (KycService.TaxChanged(hospital.Gstin, hospital.Pan, gstin, pan))
                await ClearOrgChecksAsync(ReviewerSubjects.Hospital, hospital.Id, ct);
            KycService.ReopenOrgIfTaxChanged(hospital, gstin, pan);
            hospital.GstEnabled = req.GstEnabled;
            hospital.Gstin = gstin;
            hospital.LegalName = req.LegalName;
            hospital.Address = req.Address;
            hospital.Pan = pan;
            hospital.Sac = sac;
            hospital.InterState = req.InterState;
            hospital.CgstPercent = split.Cgst;
            hospital.SgstPercent = split.Sgst;
            hospital.IgstPercent = split.Igst;
            hospital.PlaceOfSupplyStateId = req.PlaceOfSupplyStateId;
            hospital.InvoicePrefix = prefix;
        }
        else if (_access.Current.Role == AppRoles.AgencyAdmin)
        {
            var agency = await _access.RequireAgencyAsync(ct);
            if (KycService.TaxChanged(agency.Gstin, agency.Pan, gstin, pan))
                await ClearOrgChecksAsync(ReviewerSubjects.Agency, agency.Id, ct);
            KycService.ReopenOrgIfTaxChanged(agency, gstin, pan);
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
            if (KycService.TaxChanged(cg.Gstin, cg.Pan, gstin, pan))
                await ClearOrgChecksAsync(ReviewerSubjects.Caregiver, cg.Id, ct);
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
        if (_access.Current.Role == AppRoles.HospitalCoordinator)
        {
            var hospital = await CurrentHospitalAsync(ct);
            return MapGst(hospital.GstEnabled, hospital.Gstin, hospital.LegalName, hospital.Address, hospital.Pan, hospital.Sac,
                hospital.InterState, hospital.CgstPercent, hospital.SgstPercent, hospital.IgstPercent,
                hospital.PlaceOfSupplyStateId ?? hospital.StateId, hospital.InvoicePrefix);
        }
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

    public async Task<ChargesDto> GetChargesAsync(CancellationToken ct)
    {
        var cg = await _access.RequireCaregiverAsync(ct);
        return new ChargesDto(cg.HourlyRate, cg.TwelveHourRate, cg.LiveInDayRate);
    }

    public async Task<ChargesDto> SetChargesAsync(ChargesRequest req, CancellationToken ct)
    {
        var cg = await _access.RequireCaregiverAsync(ct);
        cg.HourlyRate = req.HourlyRate;
        cg.TwelveHourRate = req.TwelveHourRate;
        cg.LiveInDayRate = req.LiveInDayRate;
        await _db.SaveChangesAsync(ct);
        return new ChargesDto(cg.HourlyRate, cg.TwelveHourRate, cg.LiveInDayRate);
    }

    public async Task<OrgCutDto> GetOrgCutAsync(CancellationToken ct)
    {
        if (_access.Current.Role == AppRoles.HospitalCoordinator)
        {
            var hospital = await CurrentHospitalAsync(ct);
            return new OrgCutDto(hospital.StaffCutPercent);
        }
        var agency = await _access.RequireAgencyAsync(ct);
        return new OrgCutDto(agency.StaffCutPercent);
    }

    public async Task<OrgCutDto> SetOrgCutAsync(OrgCutRequest req, CancellationToken ct)
    {
        RequireCut(req.StaffCutPercent);
        if (_access.Current.Role == AppRoles.HospitalCoordinator)
        {
            var hospital = await CurrentHospitalAsync(ct);
            hospital.StaffCutPercent = req.StaffCutPercent;
            await _db.SaveChangesAsync(ct);
            return new OrgCutDto(hospital.StaffCutPercent);
        }
        var agency = await _access.RequireAgencyAsync(ct);
        agency.StaffCutPercent = req.StaffCutPercent;
        await _db.SaveChangesAsync(ct);
        return new OrgCutDto(agency.StaffCutPercent);
    }

    public async Task<PaymentDetailsDto> GetPaymentDetailsAsync(CancellationToken ct)
    {
        var payee = await CurrentPayeeAsync(ct);
        return new PaymentDetailsDto(payee.Upi, payee.Name, payee.Note, payee.HasQr);
    }

    public async Task<PaymentDetailsDto> SetPaymentDetailsAsync(PaymentDetailsRequest req, CancellationToken ct)
    {
        var upi = CleanUpi(req.UpiId);
        var name = Clean(req.PayeeName, 120);
        var note = Clean(req.Note, 240);
        if (_access.Current.Role == AppRoles.HospitalCoordinator)
        {
            var hospital = await CurrentHospitalAsync(ct);
            hospital.UpiId = upi;
            hospital.PayeeName = name;
            hospital.PaymentNote = note;
            await _db.SaveChangesAsync(ct);
            return new PaymentDetailsDto(hospital.UpiId, hospital.PayeeName, hospital.PaymentNote, !string.IsNullOrEmpty(hospital.PaymentQrKey));
        }
        if (_access.Current.Role == AppRoles.AgencyAdmin)
        {
            var agency = await _access.RequireAgencyAsync(ct);
            agency.UpiId = upi;
            agency.PayeeName = name;
            agency.PaymentNote = note;
            await _db.SaveChangesAsync(ct);
            return new PaymentDetailsDto(agency.UpiId, agency.PayeeName, agency.PaymentNote, !string.IsNullOrEmpty(agency.PaymentQrKey));
        }
        var cg = await _access.RequireCaregiverAsync(ct);
        cg.UpiId = upi;
        cg.PayeeName = name;
        cg.PaymentNote = note;
        await _db.SaveChangesAsync(ct);
        return new PaymentDetailsDto(cg.UpiId, cg.PayeeName, cg.PaymentNote, !string.IsNullOrEmpty(cg.PaymentQrKey));
    }

    public async Task SavePaymentQrAsync(Stream content, CancellationToken ct)
    {
        var (key, type) = await _photos.SaveAsync(content, ct);
        string? previous = null;
        if (_access.Current.Role == AppRoles.HospitalCoordinator)
        {
            var hospital = await CurrentHospitalAsync(ct);
            previous = hospital.PaymentQrKey;
            hospital.PaymentQrKey = key;
            hospital.PaymentQrContentType = type;
        }
        else if (_access.Current.Role == AppRoles.AgencyAdmin)
        {
            var agency = await _access.RequireAgencyAsync(ct);
            previous = agency.PaymentQrKey;
            agency.PaymentQrKey = key;
            agency.PaymentQrContentType = type;
        }
        else
        {
            var cg = await _access.RequireCaregiverAsync(ct);
            previous = cg.PaymentQrKey;
            cg.PaymentQrKey = key;
            cg.PaymentQrContentType = type;
        }
        await _db.SaveChangesAsync(ct);
        if (!string.IsNullOrEmpty(previous)) await _photos.DeleteAsync(previous, ct);
    }

    public async Task<(Stream Content, string ContentType)> OpenMyPaymentQrAsync(CancellationToken ct)
    {
        var payee = await CurrentPayeeAsync(ct);
        return await OpenQrAsync(payee.QrKey, ct);
    }

    public async Task<(Stream Content, string ContentType)> OpenInvoicePaymentQrAsync(int invoiceId, CancellationToken ct)
    {
        var inv = await _db.Invoices.FirstOrDefaultAsync(i => i.Id == invoiceId, ct) ?? throw new AppException("Invoice not found.", 404);
        if (inv.IsCommission) throw new AppException("This bill has no payment QR.", 404);
        await _access.EnsureEpisodeAccessAsync(inv.EpisodeId, ct);
        var payee = await PayeeForAsync(inv, ct);
        return await OpenQrAsync(payee.QrKey, ct);
    }

    async Task<HospitalOrg> CurrentHospitalAsync(CancellationToken ct)
    {
        var link = await _access.RequireHospitalAsync(ct);
        return await _db.Hospitals.FirstAsync(h => h.Id == link.HospitalOrgId, ct);
    }

    async Task<Payee> CurrentPayeeAsync(CancellationToken ct)
    {
        if (_access.Current.Role == AppRoles.HospitalCoordinator)
        {
            var hospital = await CurrentHospitalAsync(ct);
            return PayeeFrom(hospital.PayeeName, hospital.UpiId, hospital.PaymentNote, hospital.PaymentQrKey);
        }
        if (_access.Current.Role == AppRoles.AgencyAdmin)
        {
            var agency = await _access.RequireAgencyAsync(ct);
            return PayeeFrom(agency.PayeeName, agency.UpiId, agency.PaymentNote, agency.PaymentQrKey);
        }
        var cg = await _access.RequireCaregiverAsync(ct);
        return PayeeFrom(cg.PayeeName, cg.UpiId, cg.PaymentNote, cg.PaymentQrKey);
    }

    async Task<List<InvoiceDto>> MapWithPayees(List<Invoice> rows, CancellationToken ct)
    {
        var list = new List<InvoiceDto>(rows.Count);
        foreach (var row in rows)
        {
            var payee = row.IsCommission ? new Payee(null, null, null, null) : await PayeeForAsync(row, ct);
            var dto = new InvoiceDto(
                row.Id, row.Number, row.Total, row.Tax, row.PaymentStatus, row.PaymentMode, row.GstEnabledSnapshot, row.IssuedAt, row.IsCommission,
                row.Episode?.Elder?.FullName, row.Episode?.Elder?.Family?.User?.FullName,
                row.OrgCutPercent, row.OrgCutAmount, row.StaffShare, row.PlatformFeeAmount, row.ServiceMode,
                payee.HasQr, payee.Name, payee.Upi, payee.Note);
            list.Add(dto);
        }
        return list;
    }

    async Task<Payee> PayeeForAsync(Invoice inv, CancellationToken ct)
    {
        if (inv.HospitalOrgId is int hospitalId)
        {
            var hospital = await _db.Hospitals.AsNoTracking().FirstOrDefaultAsync(h => h.Id == hospitalId, ct);
            if (hospital is not null) return PayeeFrom(hospital.PayeeName ?? hospital.Name, hospital.UpiId, hospital.PaymentNote, hospital.PaymentQrKey);
        }
        if (inv.AgencyId is int agencyId && inv.OrgCutPercent > 0)
        {
            var agency = await _db.Agencies.AsNoTracking().FirstOrDefaultAsync(a => a.Id == agencyId, ct);
            if (agency is not null) return PayeeFrom(agency.PayeeName ?? agency.Name, agency.UpiId, agency.PaymentNote, agency.PaymentQrKey);
        }
        if (inv.CaregiverId is int caregiverId)
        {
            var cg = await _db.Caregivers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == caregiverId, ct);
            if (cg is not null) return PayeeFrom(cg.PayeeName ?? cg.LegalName, cg.UpiId, cg.PaymentNote, cg.PaymentQrKey);
        }
        return new Payee(null, null, null, null);
    }

    async Task<(Stream Content, string ContentType)> OpenQrAsync(string? key, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(key)) throw new AppException("No payment QR has been uploaded.", 404);
        var file = await _photos.OpenAsync(key, ct) ?? throw new AppException("No payment QR has been uploaded.", 404);
        return (file.Content, file.ContentType);
    }

    static InvoiceDto WithPayee(InvoiceDto dto, Payee payee) =>
        dto with { HasPaymentQr = payee.HasQr, PayeeName = payee.Name, PayeeUpi = payee.Upi, PaymentNote = payee.Note };

    static Payee PayeeFrom(string? name, string? upi, string? note, string? key) =>
        new(string.IsNullOrWhiteSpace(name) ? null : name.Trim(), string.IsNullOrWhiteSpace(upi) ? null : upi.Trim(), string.IsNullOrWhiteSpace(note) ? null : note.Trim(), key);

    static string? CleanUpi(string? value)
    {
        var upi = Clean(value, 100);
        if (upi is null) return null;
        var at = upi.IndexOf('@');
        if (at < 2 || at > upi.Length - 3) throw new AppException("Enter a UPI id such as name@bank.");
        return upi;
    }

    async Task ClearOrgChecksAsync(string subjectKind, int subjectId, CancellationToken ct)
    {
        var rows = await _db.ReviewerChecks.Where(c => c.SubjectKind == subjectKind && c.SubjectId == subjectId).ToListAsync(ct);
        if (rows.Count == 0) return;
        _db.ReviewerChecks.RemoveRange(rows);
    }

    static string? Clean(string? value, int max)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var text = value.Trim();
        if (text.Length > max) throw new AppException($"Use at most {max} characters.");
        return text;
    }

    static string ServiceLabel(CareMode mode) => mode switch
    {
        CareMode.LiveIn => "Live-in day",
        CareMode.TwelveHour => "12-hour shift",
        _ => "Hourly care"
    };

    static string H(string? value) => System.Net.WebUtility.HtmlEncode(value ?? "");

    readonly record struct Payee(string? Name, string? Upi, string? Note, string? QrKey)
    {
        public bool HasQr => !string.IsNullOrEmpty(QrKey);
    }
}
