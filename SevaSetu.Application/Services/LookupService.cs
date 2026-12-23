using Microsoft.EntityFrameworkCore;
using SevaSetu.Application.Common;
using SevaSetu.Application.Dtos;

namespace SevaSetu.Application.Services;

public class LookupService
{
    private readonly IAppDbContext _db;
    public LookupService(IAppDbContext db) => _db = db;

    public async Task EnsureRegisterRoleAsync(string code, CancellationToken ct)
    {
        var ok = await _db.RegisterRoles.AnyAsync(r => r.IsActive && r.Code == code, ct);
        if (!ok) throw new AppException("This register option is not available.");
    }

    public Task<List<RegisterRoleDto>> RegisterRolesAsync(CancellationToken ct) =>
        _db.RegisterRoles.AsNoTracking()
            .Where(r => r.IsActive)
            .OrderBy(r => r.SortOrder)
            .Select(r => new RegisterRoleDto(r.Id, r.Code, r.DisplayName))
            .ToListAsync(ct);

    public Task<List<GeoCountryDto>> CountriesAsync(CancellationToken ct) =>
        _db.Countries.AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new GeoCountryDto(c.Id, c.Name, c.Iso2))
            .ToListAsync(ct);

    public Task<List<GeoStateDto>> StatesAsync(int countryId, CancellationToken ct) =>
        _db.States.AsNoTracking()
            .Where(s => s.CountryId == countryId)
            .OrderBy(s => s.Name)
            .Select(s => new GeoStateDto(s.Id, s.Name, s.Code, s.CountryId))
            .ToListAsync(ct);

    public Task<List<GeoDistrictDto>> DistrictsAsync(int stateId, CancellationToken ct) =>
        _db.Districts.AsNoTracking()
            .Where(d => d.StateId == stateId)
            .OrderBy(d => d.Name)
            .Select(d => new GeoDistrictDto(d.Id, d.Name, d.StateId))
            .ToListAsync(ct);

    public async Task<ResolvedAddress> ResolveAddressAsync(AddressInput? input, CancellationToken ct)
    {
        if (input is null) throw new AppException("Address is required.");
        if (string.IsNullOrWhiteSpace(input.City)) throw new AppException("City is required.");
        if (string.IsNullOrWhiteSpace(input.HouseNumber)) throw new AppException("House number is required.");
        if (string.IsNullOrWhiteSpace(input.Line1)) throw new AppException("Address line 1 is required.");
        var pin = RegexDigits(input.Pincode);
        if (pin.Length != 6) throw new AppException("Pincode must be 6 digits.");

        var district = await _db.Districts.AsNoTracking()
            .Include(d => d.State)
            .ThenInclude(s => s.Country)
            .FirstOrDefaultAsync(d => d.Id == input.DistrictId, ct)
            ?? throw new AppException("Choose a valid district.");
        if (district.StateId != input.StateId || district.State.CountryId != input.CountryId)
            throw new AppException("Country, state and district do not match.");

        return new ResolvedAddress(
            district.State.CountryId,
            district.StateId,
            district.Id,
            input.City.Trim(),
            pin,
            input.HouseNumber.Trim(),
            input.Line1.Trim(),
            string.IsNullOrWhiteSpace(input.Line2) ? null : input.Line2.Trim(),
            string.IsNullOrWhiteSpace(input.Nearby) ? null : input.Nearby.Trim());
    }

    public static string RequirePan(string? pan)
    {
        var value = (pan ?? "").Trim().ToUpperInvariant();
        if (!System.Text.RegularExpressions.Regex.IsMatch(value, "^[A-Z]{5}[0-9]{4}[A-Z]$"))
            throw new AppException("PAN must look like ABCDE1234F.");
        return value;
    }

    public static string MaskAadhaar(string? aadhaar)
    {
        var value = RegexDigits(aadhaar);
        if (value.Length == 4) return value;
        if (value.Length != 12) throw new AppException("Aadhaar must be 12 digits, or already stored as last 4.");
        return value[^4..];
    }

    public static string DisplayAadhaar(string? stored)
    {
        var last4 = RegexDigits(stored);
        if (last4.Length == 0) return "—";
        if (last4.Length > 4) last4 = last4[^4..];
        return $"XXXX-XXXX-{last4}";
    }

    public static string? OptionalAadhaar(string? aadhaar, bool consent)
    {
        var value = RegexDigits(aadhaar);
        if (value.Length == 0) return null;
        if (!consent) throw new AppException("Consent is required to use Aadhaar. You can use passport, voter ID, or driving licence instead.");
        return MaskAadhaar(value);
    }

    public static IdentityKind ParseIdKind(string? kind)
    {
        return (kind ?? "").Trim().ToLowerInvariant() switch
        {
            "aadhaar" or "0" => IdentityKind.Aadhaar,
            "passport" or "1" => IdentityKind.Passport,
            "voter" or "2" => IdentityKind.Voter,
            "dl" or "licence" or "license" or "3" => IdentityKind.Dl,
            _ => IdentityKind.Aadhaar
        };
    }

    public static (IdentityKind Kind, string? AadhaarLast4, string? AltId) RequireIdentity(string? aadhaar, bool aadhaarConsent, string? idKind, string? altId)
    {
        var kind = ParseIdKind(idKind);
        var masked = OptionalAadhaar(aadhaar, aadhaarConsent);
        if (kind == IdentityKind.Aadhaar)
        {
            if (masked is null) throw new AppException("Give Aadhaar with consent, or choose passport, voter ID, or driving licence.");
            return (IdentityKind.Aadhaar, masked, null);
        }
        var number = (altId ?? "").Trim().ToUpperInvariant();
        if (number.Length < 6) throw new AppException("Enter a valid passport, voter ID, or driving licence number.");
        return (kind, masked, number);
    }

    public static void RequireClinicalCouncil(CaregiverKind kind, string? councilName, string? number, DateTime? expiry)
    {
        if (!CareKinds.IsClinical(kind)) return;
        var name = (councilName ?? "").Trim();
        var reg = (number ?? "").Trim();
        if (name.Length < 3)
            throw new AppException(kind == CaregiverKind.Physio
                ? "Enter the state physiotherapy council."
                : "Enter the state nursing council.");
        if (reg.Length < 3)
            throw new AppException(kind == CaregiverKind.Physio
                ? "Enter the state physiotherapy council registration number."
                : "Enter the state nursing council RN/RM number.");
        if (expiry is null)
            throw new AppException("Enter the council registration expiry.");
        if (expiry.Value.Date < DateTime.UtcNow.Date)
            throw new AppException("Council registration has expired.");
    }

    public static string? OptionalNuid(CaregiverKind kind, string? nuid)
    {
        var value = (nuid ?? "").Trim().ToUpperInvariant();
        if (value.Length == 0) return null;
        if (kind != CaregiverKind.Nurse)
            throw new AppException("NUID is only for a nurse. A physio uses the state physiotherapy council number.");
        if (value.Length is < 6 or > 20 || !System.Text.RegularExpressions.Regex.IsMatch(value, "^[A-Z0-9]+$"))
            throw new AppException("NUID must be 6 to 20 letters or digits.");
        return value;
    }

    public static (string? Number, string? Authority) RequireClinicalLicence(bool claims, string? number, string? authority)
    {
        var licence = RequireClinicalLicence(claims, number, authority, null, requireExpiry: false);
        return (licence.Number, licence.Authority);
    }

    public static (string? Number, string? Authority, DateTime? Expiry) RequireClinicalLicence(bool claims, string? number, string? authority, DateTime? expiry, bool requireExpiry)
    {
        if (!claims) return (null, null, null);
        var no = (number ?? "").Trim();
        var who = (authority ?? "").Trim();
        if (no.Length < 3)
            throw new AppException("Enter the clinical establishment or nursing-home licence number.");
        if (who.Length < 3)
            throw new AppException("Enter the authority that issued the clinical licence.");
        if (requireExpiry)
        {
            if (expiry is null)
                throw new AppException("Enter the clinical licence expiry.");
            if (expiry.Value.Date < DateTime.UtcNow.Date)
                throw new AppException("The clinical licence has expired.");
        }
        return (no, who, expiry?.Date);
    }

    public static readonly string[] OrgEntityTypes =
        ["Proprietorship", "Partnership", "Llp", "PrivateLimited", "Trust", "Society", "Other"];

    public static string RequireEntityType(string? entityType)
    {
        var value = (entityType ?? "").Trim();
        var match = OrgEntityTypes.FirstOrDefault(t => t.Equals(value, StringComparison.OrdinalIgnoreCase));
        if (match is null)
            throw new AppException("Choose the organisation type.");
        return match;
    }

    public static bool CinRequired(string? entityType) =>
        entityType is "Llp" or "PrivateLimited";

    public static string? RequireCin(string? entityType, string? cin)
    {
        var value = (cin ?? "").Trim().ToUpperInvariant();
        if (!CinRequired(entityType))
            return value.Length == 0 ? null : value;
        if (value.Length < 6)
            throw new AppException("Enter the CIN or LLPIN.");
        return value;
    }

    public static string RequirePersonName(string? name, string label)
    {
        var value = (name ?? "").Trim();
        if (value.Length < 2) throw new AppException($"Enter the {label}.");
        return value;
    }

    public static string RequireEmail(string? email)
    {
        var value = (email ?? "").Trim();
        if (value.Length < 5 || !value.Contains('@') || value.StartsWith('@') || value.EndsWith('@'))
            throw new AppException("Enter a valid official email.");
        return value;
    }

    public static string RequireMobile(string? mobile)
    {
        var value = RegexDigits(mobile);
        if (value.Length < 8) throw new AppException("Enter a valid mobile number.");
        return value;
    }

    public static void RequireTerms(bool accepted)
    {
        if (!accepted) throw new AppException("Accept the Terms and Privacy notice to continue.");
    }

    public static void RequireAdult(int age)
    {
        if (age < 18) throw new AppException("This app is for adults 18 and over. Do not add a minor.");
    }

    public static string RequireGstin(string? gstin)
    {
        var value = (gstin ?? "").Trim().ToUpperInvariant();
        if (value.Length != 15) throw new AppException("GSTIN must be 15 characters.");
        if (!System.Text.RegularExpressions.Regex.IsMatch(value, "^[0-9]{2}[A-Z]{5}[0-9]{4}[A-Z][1-9A-Z]Z[0-9A-Z]$"))
            throw new AppException("GSTIN format is invalid.");
        const string map = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        var sum = 0;
        for (var i = 0; i < 14; i++)
        {
            var code = map.IndexOf(value[i]);
            if (code < 0) throw new AppException("GSTIN format is invalid.");
            var prod = code * ((i % 2) + 1);
            sum += prod / 36 + prod % 36;
        }
        var check = (36 - (sum % 36)) % 36;
        if (value[14] != map[check]) throw new AppException("GSTIN checksum is invalid.");
        return value;
    }

    public static string? OptionalGstin(string? gstin)
    {
        var value = (gstin ?? "").Trim();
        return value.Length == 0 ? null : RequireGstin(value);
    }

    public static string? OptionalPan(string? pan)
    {
        var value = (pan ?? "").Trim();
        return value.Length == 0 ? null : RequirePan(value);
    }

    public static string RequireSac(string? sac)
    {
        var value = RegexDigits(sac);
        if (value.Length is < 4 or > 6) throw new AppException("SAC must be 4 to 6 digits (default 9993).");
        return value;
    }

    public static string InvoicePrefix(string? prefix)
    {
        var value = System.Text.RegularExpressions.Regex.Replace((prefix ?? "").Trim().ToUpperInvariant(), "[^A-Z0-9]", "");
        if (value.Length == 0) value = "SS";
        if (value.Length > 8) throw new AppException("Invoice prefix must be up to 8 letters or digits.");
        return value;
    }

    public static (decimal Cgst, decimal Sgst, decimal Igst) SplitGst(bool enabled, bool interState, decimal rate)
    {
        if (!enabled || rate <= 0) return (0, 0, 0);
        if (rate > 28) throw new AppException("GST rate cannot be over 28%.");
        if (interState) return (0, 0, rate);
        var half = Math.Round(rate / 2m, 2);
        return (half, rate - half, 0);
    }

    public static void ApplyAddress(IHasPostalAddress target, ResolvedAddress addr)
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

    public static string FormatLine(ResolvedAddress a) =>
        string.Join(", ", new[] { a.HouseNumber, a.Line1, a.Line2, a.Nearby, a.City, a.Pincode }.Where(s => !string.IsNullOrWhiteSpace(s)));

    private static string RegexDigits(string? value) =>
        System.Text.RegularExpressions.Regex.Replace(value ?? "", @"\D", "");
}

public record ResolvedAddress(
    int CountryId,
    int StateId,
    int DistrictId,
    string City,
    string Pincode,
    string HouseNumber,
    string Line1,
    string? Line2,
    string? Nearby);
