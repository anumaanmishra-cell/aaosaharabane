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

    public static string RequireAadhaar(string? aadhaar)
    {
        var value = RegexDigits(aadhaar);
        if (value.Length != 12) throw new AppException("Aadhaar must be 12 digits.");
        return value;
    }

    public static string RequireGstin(string? gstin)
    {
        var value = (gstin ?? "").Trim().ToUpperInvariant();
        if (value.Length != 15) throw new AppException("GSTIN must be 15 characters.");
        return value;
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
