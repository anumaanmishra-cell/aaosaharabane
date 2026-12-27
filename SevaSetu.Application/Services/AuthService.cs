using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using SevaSetu.Application.Common;
using SevaSetu.Application.Dtos;

namespace SevaSetu.Application.Services;

public class AuthService
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly IAppDbContext _db;
    private readonly IConfiguration _config;
    private readonly LookupService _lookup;
    private readonly IHostEnvironment _env;
    private readonly IOtpNotifier _otp;

    public AuthService(UserManager<ApplicationUser> users, IAppDbContext db, IConfiguration config, LookupService lookup, IHostEnvironment env, IOtpNotifier otp)
    {
        _users = users;
        _db = db;
        _config = config;
        _lookup = lookup;
        _env = env;
        _otp = otp;
    }

    public async Task<AuthResponse> RegisterFamilyAsync(RegisterFamilyRequest req, CancellationToken ct)
    {
        await _lookup.EnsureRegisterRoleAsync("family", ct);
        LookupService.RequireTerms(req.AcceptedTerms);
        var addr = await _lookup.ResolveAddressAsync(req.Address, ct);
        var (user, phone) = await CreateUserAsync(req.FullName, req.Phone, req.Password, AppRoles.Family, ct, req.AcceptedTerms, req.ConsentWhatsApp, req.ConsentHealthRecords);
        var family = new FamilyProfile { UserId = user.Id, Phone = phone };
        Apply(family, addr);
        _db.Families.Add(family);
        await _db.SaveChangesAsync(ct);
        return await IssueAsync(user);
    }

    public async Task<AuthResponse> RegisterCaregiverAsync(RegisterCaregiverRequest req, CancellationToken ct)
    {
        await _lookup.EnsureRegisterRoleAsync("caregiver", ct);
        LookupService.RequireTerms(req.AcceptedTerms);
        LookupService.RequireClinicalCouncil(req.Kind, req.CouncilName, req.CouncilNumber, req.CouncilExpiry);
        var addr = await _lookup.ResolveAddressAsync(req.Address, ct);
        var pan = LookupService.RequirePan(req.Pan);
        var id = LookupService.RequireIdentity(req.Aadhaar, req.AadhaarConsent, req.IdKind, req.AltIdNumber);
        var nuid = LookupService.OptionalNuid(req.Kind, req.Nuid);
        var (user, phone) = await CreateUserAsync(req.FullName, req.Phone, req.Password, AppRoles.Caregiver, ct, req.AcceptedTerms, req.ConsentWhatsApp, true);
        var profile = new CaregiverProfile
        {
            UserId = user.Id,
            Phone = phone,
            Kind = req.Kind,
            Years = req.Years <= 0 ? 1 : req.Years,
            Languages = string.IsNullOrWhiteSpace(req.Languages) ? "Hindi, English" : req.Languages.Trim(),
            Gender = req.Gender,
            HourlyRate = req.HourlyRate <= 0 ? 300 : req.HourlyRate,
            LiveInOk = req.LiveInOk,
            KycStatus = KycStatus.Pending,
            Pan = pan,
            Aadhaar = AadhaarCheck.FromLast4(id.AadhaarLast4),
            AadhaarConsent = req.AadhaarConsent && id.AadhaarLast4 != null,
            IdKind = id.Kind,
            AltIdNumber = id.AltId,
            CouncilName = string.IsNullOrWhiteSpace(req.CouncilName) ? null : req.CouncilName.Trim(),
            CouncilNumber = string.IsNullOrWhiteSpace(req.CouncilNumber) ? null : req.CouncilNumber.Trim(),
            CouncilExpiry = req.CouncilExpiry,
            Nuid = nuid,
            Address = LookupService.FormatLine(addr)
        };
        Apply(profile, addr);
        _db.Caregivers.Add(profile);
        await _db.SaveChangesAsync(ct);
        return await IssueAsync(user);
    }

    public async Task<AuthResponse> RegisterAgencyAsync(RegisterAgencyRequest req, CancellationToken ct)
    {
        await _lookup.EnsureRegisterRoleAsync("agency", ct);
        LookupService.RequireTerms(req.AcceptedTerms);
        var addr = await _lookup.ResolveAddressAsync(req.Address, ct);
        var pan = LookupService.RequirePan(req.Pan);
        var gstin = LookupService.RequireGstin(req.Gstin);
        var signer = LookupService.OptionalAadhaar(req.SignerAadhaar, req.AadhaarConsent);
        var licence = LookupService.RequireClinicalLicence(req.ClaimsClinicalNursing, req.ClinicalLicenceNo, req.ClinicalLicenceAuthority);
        var (user, phone) = await CreateUserAsync(req.FullName, req.Phone, req.Password, AppRoles.AgencyAdmin, ct, req.AcceptedTerms, req.ConsentWhatsApp, false);
        var line = LookupService.FormatLine(addr);
        var agency = new Agency
        {
            Name = req.AgencyName.Trim(),
            LegalName = string.IsNullOrWhiteSpace(req.LegalName) ? req.AgencyName.Trim() : req.LegalName.Trim(),
            Pan = pan,
            Gstin = gstin,
            Aadhaar = AadhaarCheck.FromLast4(signer),
            Cin = string.IsNullOrWhiteSpace(req.Cin) ? null : req.Cin.Trim().ToUpperInvariant(),
            ClaimsClinicalNursing = req.ClaimsClinicalNursing,
            ClinicalLicenceNo = licence.Number,
            ClinicalLicenceAuthority = licence.Authority,
            KycStatus = KycStatus.Pending,
            Address = line
        };
        Apply(agency, addr);
        _db.Agencies.Add(agency);
        await _db.SaveChangesAsync(ct);
        var staff = new CaregiverProfile
        {
            UserId = user.Id,
            Phone = phone,
            Kind = CaregiverKind.Attendant,
            AgencyId = agency.Id,
            KycStatus = KycStatus.Pending,
            HourlyRate = 0,
            Address = line
        };
        Apply(staff, addr);
        _db.Caregivers.Add(staff);
        await _db.SaveChangesAsync(ct);
        return await IssueAsync(user);
    }

    public async Task<AuthResponse> RegisterHospitalAsync(RegisterHospitalRequest req, CancellationToken ct)
    {
        await _lookup.EnsureRegisterRoleAsync("hospital", ct);
        LookupService.RequireTerms(req.AcceptedTerms);
        var addr = await _lookup.ResolveAddressAsync(req.Address, ct);
        var pan = LookupService.RequirePan(req.Pan);
        var gstin = LookupService.RequireGstin(req.Gstin);
        var signer = LookupService.OptionalAadhaar(req.SignerAadhaar, req.AadhaarConsent);
        var licence = LookupService.RequireClinicalLicence(req.ClaimsClinicalNursing, req.ClinicalLicenceNo, req.ClinicalLicenceAuthority);
        var (user, phone) = await CreateUserAsync(req.FullName, req.Phone, req.Password, AppRoles.HospitalCoordinator, ct, req.AcceptedTerms, req.ConsentWhatsApp, false);
        var hospital = new HospitalOrg
        {
            Name = req.HospitalName.Trim(),
            LegalName = string.IsNullOrWhiteSpace(req.LegalName) ? req.HospitalName.Trim() : req.LegalName.Trim(),
            Pan = pan,
            Gstin = gstin,
            Aadhaar = AadhaarCheck.FromLast4(signer),
            Cin = string.IsNullOrWhiteSpace(req.Cin) ? null : req.Cin.Trim().ToUpperInvariant(),
            ClaimsClinicalNursing = req.ClaimsClinicalNursing,
            ClinicalLicenceNo = licence.Number,
            ClinicalLicenceAuthority = licence.Authority,
            KycStatus = KycStatus.Pending
        };
        Apply(hospital, addr);
        _db.Hospitals.Add(hospital);
        await _db.SaveChangesAsync(ct);
        _db.HospitalCoordinators.Add(new HospitalCoordinator { UserId = user.Id, Phone = phone, HospitalOrgId = hospital.Id });
        await _db.SaveChangesAsync(ct);
        return await IssueAsync(user);
    }

    public async Task<AuthResponse> RegisterElderAsync(RegisterElderRequest req, CancellationToken ct)
    {
        await _lookup.EnsureRegisterRoleAsync("elder", ct);
        LookupService.RequireTerms(req.AcceptedTerms);
        LookupService.RequireAdult(req.Age);
        if (!req.ConsentHealth) throw new AppException("Health-data consent is required.");
        var addr = await _lookup.ResolveAddressAsync(req.Address, ct);
        var id = LookupService.RequireIdentity(req.Aadhaar, req.AadhaarConsent, req.IdKind, req.AltIdNumber);
        var (user, phone) = await CreateUserAsync(req.FullName, req.Phone, req.Password, AppRoles.Elder, ct, req.AcceptedTerms, req.ConsentWhatsApp, req.ConsentHealth);
        var family = new FamilyProfile { UserId = user.Id, Phone = phone };
        Apply(family, addr);
        _db.Families.Add(family);
        await _db.SaveChangesAsync(ct);
        var elder = new Elder
        {
            FamilyId = family.Id,
            UserId = user.Id,
            FullName = req.FullName.Trim(),
            Age = req.Age,
            Gender = string.IsNullOrWhiteSpace(req.Gender) ? null : req.Gender.Trim(),
            Address = LookupService.FormatLine(addr),
            Aadhaar = AadhaarCheck.FromLast4(id.AadhaarLast4),
            Conditions = req.Conditions,
            Allergies = req.Allergies,
            EmergencyContact = phone,
            ConsentHealth = req.ConsentHealth,
            ConsentPhotos = req.ConsentPhotos
        };
        Apply(elder, addr);
        _db.Elders.Add(elder);
        await _db.SaveChangesAsync(ct);
        return await IssueAsync(user);
    }

    private static void Apply(IHasPostalAddress target, ResolvedAddress addr)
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

    public async Task<AuthResponse> LoginAsync(AuthRequest req)
    {
        var identifier = req.Email?.Trim() ?? "";
        ApplicationUser? user;
        if (identifier.Contains('@'))
            user = await _users.FindByEmailAsync(identifier);
        else
        {
            var phone = NormalizePhone(identifier);
            user = await _users.FindByNameAsync(phone)
                ?? await _users.Users.FirstOrDefaultAsync(u => u.PhoneNumber == phone);
        }
        if (user is null)
            throw new AppException("Invalid credentials.", 401);
        if (!user.LockoutEnabled)
            await _users.SetLockoutEnabledAsync(user, true);
        if (await _users.IsLockedOutAsync(user))
            throw new AppException("Account is locked. Try again later.", 423);
        if (!await _users.CheckPasswordAsync(user, req.Password))
        {
            await _users.AccessFailedAsync(user);
            if (await _users.IsLockedOutAsync(user))
                throw new AppException("Account is locked. Try again later.", 423);
            throw new AppException("Invalid credentials.", 401);
        }
        await _users.ResetAccessFailedCountAsync(user);
        if (!user.IsActive)
            throw new AppException("Account is disabled.", 403);
        await EnsureOrgOpenAsync(user);
        var roles = await _users.GetRolesAsync(user);
        if (NeedsOtp(roles) && (_env.IsDevelopment() || _otp.IsConfigured))
            return await StartLoginOtpAsync(user);
        return await IssueAsync(user);
    }

    public async Task<ForgotPasswordResponse> ForgotPasswordAsync(ForgotPasswordRequest req, CancellationToken ct)
    {
        const string message = "If that account exists, a reset link was sent.";
        var user = await FindUserAsync(req.Identifier);
        if (user is null || !user.IsActive)
            return new ForgotPasswordResponse(message);
        var token = await _users.GeneratePasswordResetTokenAsync(user);
        await _otp.SendPasswordResetAsync(user, token, ct);
        return new ForgotPasswordResponse(message, _env.IsDevelopment() ? token : null);
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest req, CancellationToken ct)
    {
        if (!PasswordRule.IsStrong(req.NewPassword))
            throw new AppException(PasswordRule.Message);
        var user = await FindUserAsync(req.Identifier) ?? throw new AppException("Reset link is invalid or expired.", 400);
        var result = await _users.ResetPasswordAsync(user, req.Token, req.NewPassword);
        if (!result.Succeeded)
            throw new AppException("Reset link is invalid or expired.", 400);
        await _users.ResetAccessFailedCountAsync(user);
        await _users.SetLockoutEndDateAsync(user, null);
        var tokens = await _db.RefreshTokens.Where(r => r.UserId == user.Id && !r.Revoked).ToListAsync(ct);
        foreach (var token in tokens) token.Revoked = true;
        await _db.SaveChangesAsync(ct);
    }

    async Task<ApplicationUser?> FindUserAsync(string identifier)
    {
        var value = identifier?.Trim() ?? "";
        if (value.Contains('@'))
            return await _users.FindByEmailAsync(value);
        var phone = NormalizePhone(value);
        return await _users.FindByNameAsync(phone)
            ?? await _users.Users.FirstOrDefaultAsync(u => u.PhoneNumber == phone);
    }

    static bool NeedsOtp(IList<string> roles) =>
        roles.Any(r => r is AppRoles.PlatformAdmin or AppRoles.PlatformVerifier or AppRoles.PlatformSupport
            or AppRoles.HospitalCoordinator or AppRoles.Caregiver);

    public async Task<AuthResponse> CompleteAdminOtpAsync(AdminOtpRequest req, CancellationToken ct)
    {
        if (!int.TryParse(req.ChallengeId, out var id)) throw new AppException("Enter the one-time code.", 401);
        var row = await _db.AdminOtps.FirstOrDefaultAsync(o => o.Id == id && !o.Used, ct)
            ?? throw new AppException("One-time code expired.", 401);
        if (row.ExpiresAt < DateTime.UtcNow) throw new AppException("One-time code expired.", 401);
        var hash = TokenHash.Sha256(req.Code.Trim());
        if (!string.Equals(hash, row.CodeHash, StringComparison.OrdinalIgnoreCase))
            throw new AppException("One-time code did not match.", 401);
        row.Used = true;
        await _db.SaveChangesAsync(ct);
        var user = await _users.FindByIdAsync(row.UserId) ?? throw new AppException("User not found.", 404);
        if (!user.IsActive) throw new AppException("Account is disabled.", 403);
        if (await _users.IsLockedOutAsync(user)) throw new AppException("Account is locked. Try again later.", 423);
        return await IssueAsync(user);
    }

    async Task EnsureOrgOpenAsync(ApplicationUser user)
    {
        var cg = await _db.Caregivers.FirstOrDefaultAsync(c => c.UserId == user.Id);
        if (cg?.AgencyId is int aid && await _db.Agencies.AnyAsync(a => a.Id == aid && a.Suspended))
            throw new AppException("This organisation is suspended.", 403);
        if (cg?.HospitalOrgId is int hid && await _db.Hospitals.AnyAsync(h => h.Id == hid && h.Suspended))
            throw new AppException("This organisation is suspended.", 403);
        var hospital = await _db.HospitalCoordinators.FirstOrDefaultAsync(h => h.UserId == user.Id);
        if (hospital is not null && await _db.Hospitals.AnyAsync(h => h.Id == hospital.HospitalOrgId && h.Suspended))
            throw new AppException("This organisation is suspended.", 403);
    }

    async Task<AuthResponse> StartLoginOtpAsync(ApplicationUser user)
    {
        var code = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        var row = new AdminOtp
        {
            UserId = user.Id,
            CodeHash = TokenHash.Sha256(code),
            ExpiresAt = DateTime.UtcNow.AddMinutes(10)
        };
        _db.AdminOtps.Add(row);
        await _db.SaveChangesAsync();
        await _otp.SendLoginCodeAsync(user, code, CancellationToken.None);
        var roles = await _users.GetRolesAsync(user);
        return new AuthResponse("", "", roles.FirstOrDefault() ?? AppRoles.PlatformAdmin, user.FullName, user.Email ?? "", true, row.Id.ToString(), _env.IsDevelopment() ? code : null);
    }

    public Task<AuthResponse> LoginByPhoneAsync(LoginByPhoneRequest req)
        => LoginAsync(new AuthRequest(req.Phone, req.Password));

    public async Task<AuthResponse> RefreshAsync(string refreshToken, CancellationToken ct)
    {
        var hash = TokenHash.Sha256(refreshToken);
        var stored = await _db.RefreshTokens.Include(r => r.User)
            .FirstOrDefaultAsync(r => r.Token == hash && !r.Revoked, ct)
            ?? throw new AppException("Invalid refresh token.", 401);
        if (stored.ExpiresAt < DateTime.UtcNow)
            throw new AppException("Refresh token expired.", 401);
        stored.Revoked = true;
        await _db.SaveChangesAsync(ct);
        if (!stored.User.IsActive)
            throw new AppException("Account is disabled.", 403);
        if (await _users.IsLockedOutAsync(stored.User))
            throw new AppException("Account is locked. Try again later.", 423);
        await EnsureOrgOpenAsync(stored.User);
        return await IssueAsync(stored.User);
    }

    public async Task LogoutAsync(string? refreshToken, string? userId, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(userId))
        {
            var tokens = await _db.RefreshTokens.Where(r => r.UserId == userId && !r.Revoked).ToListAsync(ct);
            foreach (var t in tokens) t.Revoked = true;
            await _db.SaveChangesAsync(ct);
            return;
        }
        if (string.IsNullOrWhiteSpace(refreshToken)) return;
        var hash = TokenHash.Sha256(refreshToken);
        var stored = await _db.RefreshTokens.FirstOrDefaultAsync(r => r.Token == hash && !r.Revoked, ct);
        if (stored is null) return;
        stored.Revoked = true;
        await _db.SaveChangesAsync(ct);
    }

    public static string NormalizePhone(string phone) => Regex.Replace(phone ?? "", @"[^\d+]", "");
    public static string PhoneEmail(string phone) => $"{NormalizePhone(phone)}@sevasetu.local";

    private async Task<(ApplicationUser user, string phone)> CreateUserAsync(string fullName, string phoneRaw, string password, string role, CancellationToken ct, bool acceptedTerms, bool consentWhatsApp, bool consentHealth)
    {
        var phone = NormalizePhone(phoneRaw);
        if (phone.Length < 8) throw new AppException("Valid mobile number is required.");
        if (await _users.Users.AnyAsync(u => u.PhoneNumber == phone, ct))
            throw new AppException("This mobile number is already registered.");
        var email = phone.Contains('@') ? phone : PhoneEmail(phone);
        var user = new ApplicationUser
        {
            UserName = phone,
            Email = email,
            FullName = fullName.Trim(),
            PhoneNumber = phone,
            EmailConfirmed = true,
            LockoutEnabled = true,
            AcceptedTermsAt = acceptedTerms ? DateTime.UtcNow : null,
            WhatsAppOptOut = !consentWhatsApp,
            ConsentHealthRecords = consentHealth
        };
        var result = await _users.CreateAsync(user, password);
        if (!result.Succeeded)
            throw new AppException(string.Join("; ", result.Errors.Select(e => e.Description)));
        await _users.AddToRoleAsync(user, role);
        return (user, phone);
    }

    private async Task<AuthResponse> IssueAsync(ApplicationUser user)
    {
        var roles = await _users.GetRolesAsync(user);
        var role = roles.FirstOrDefault() ?? AppRoles.Family;
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_config["Jwt:Key"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id),
            new Claim(ClaimTypes.NameIdentifier, user.Id),
            new Claim(ClaimTypes.Email, user.Email ?? ""),
            new Claim(ClaimTypes.Name, user.FullName),
            new Claim(ClaimTypes.Role, role),
            new Claim("role", role)
        };
        var admin = role is AppRoles.PlatformAdmin or AppRoles.PlatformVerifier or AppRoles.PlatformSupport;
        var minutes = admin ? 15 : int.Parse(_config["Jwt:AccessMinutes"] ?? "60");
        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(minutes),
            signingCredentials: creds);
        var access = new JwtSecurityTokenHandler().WriteToken(token);
        var refresh = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        _db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            Token = TokenHash.Sha256(refresh),
            ExpiresAt = DateTime.UtcNow.AddDays(admin ? 1 : 14)
        });
        await _db.SaveChangesAsync();
        return new AuthResponse(access, refresh, role, user.FullName, user.Email ?? user.PhoneNumber ?? "");
    }
}
