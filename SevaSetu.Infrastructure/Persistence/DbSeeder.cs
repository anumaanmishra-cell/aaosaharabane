using System.Reflection;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SevaSetu.Application.Common;

namespace SevaSetu.Infrastructure.Persistence;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider sp)
    {
        using var scope = sp.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();

        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in new[] { AppRoles.Family, AppRoles.Caregiver, AppRoles.AgencyAdmin, AppRoles.HospitalCoordinator, AppRoles.PlatformAdmin, AppRoles.PlatformVerifier, AppRoles.PlatformSupport, AppRoles.Elder })
        {
            if (!await roles.RoleExistsAsync(role))
                await roles.CreateAsync(new IdentityRole(role));
        }

        await SeedRegisterRolesAsync(db);
        await SeedIndiaGeoAsync(db);

        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var env = scope.ServiceProvider.GetRequiredService<IHostEnvironment>();
        var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        if (env.IsStaging() && config.GetValue("Seed:StagingUsers", false))
            await SeedStagingAccountsAsync(users, db, config);
        if (!env.IsDevelopment() || !config.GetValue("Seed:DemoUsers", false))
            return;

        async Task<ApplicationUser> EnsureUser(string email, string userName, string fullName, string phone, string password, string role)
        {
            var user = await users.FindByEmailAsync(email) ?? await users.FindByNameAsync(userName);
            if (user is null)
            {
                user = new ApplicationUser { UserName = userName, Email = email, FullName = fullName, PhoneNumber = phone, EmailConfirmed = true, LockoutEnabled = true, WhatsAppOptOut = true, AcceptedTermsAt = DateTime.UtcNow };
                var result = await users.CreateAsync(user, password);
                if (!result.Succeeded)
                    throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
                await users.AddToRoleAsync(user, role);
            }
            else if (!await users.IsInRoleAsync(user, role))
                await users.AddToRoleAsync(user, role);
            return user;
        }

        var adminPassword = RequiredSeed(config, "Seed:AdminPassword");
        var familyPassword = RequiredSeed(config, "Seed:FamilyPassword");
        var caregiverPassword = RequiredSeed(config, "Seed:CaregiverPassword");
        var agencyPassword = RequiredSeed(config, "Seed:AgencyPassword");
        var hospitalPassword = RequiredSeed(config, "Seed:HospitalPassword");
        var elderPassword = RequiredSeed(config, "Seed:ElderPassword");
        var admin = await EnsureUser("admin@sevasetu.local", "admin@sevasetu.local", "SevaSetu Admin", "9000000099", adminPassword, AppRoles.PlatformAdmin);
        await EnsureUser("verifier@sevasetu.local", "verifier@sevasetu.local", "SevaSetu Verifier", "9000000098", adminPassword, AppRoles.PlatformVerifier);
        var familyUser = await EnsureUser("family@sevasetu.local", "9811100001", "Kavita Mehra", "9811100001", familyPassword, AppRoles.Family);
        var nurseUser = await EnsureUser("nurse@sevasetu.local", "9811100002", "Anita Nurse", "9811100002", caregiverPassword, AppRoles.Caregiver);
        var att1User = await EnsureUser("attendant@sevasetu.local", "9811100003", "Ramesh Attendant", "9811100003", caregiverPassword, AppRoles.Caregiver);
        var att2User = await EnsureUser("attendant2@sevasetu.local", "9811100004", "Sita Attendant", "9811100004", caregiverPassword, AppRoles.Caregiver);
        var agencyUser = await EnsureUser("agency@sevasetu.local", "agency@sevasetu.local", "Seva Agency Admin", "9811100005", agencyPassword, AppRoles.AgencyAdmin);
        var hospitalUser = await EnsureUser("hospital@sevasetu.local", "hospital@sevasetu.local", "Dr. Coordinator", "9811100006", hospitalPassword, AppRoles.HospitalCoordinator);
        var elderUser = await EnsureUser("elder@sevasetu.local", "9811100007", "Om Prakash Mehra", "9811100007", elderPassword, AppRoles.Elder);
        var hospNurseUser = await EnsureUser("hospnurse@sevasetu.local", "9811100008", "Meera Hospital Nurse", "9811100008", caregiverPassword, AppRoles.Caregiver);

        if (!await db.Families.AnyAsync(f => f.UserId == familyUser.Id))
            db.Families.Add(new FamilyProfile { UserId = familyUser.Id, Phone = "9811100001", City = "Delhi NCR" });
        if (!await db.Agencies.AnyAsync())
            db.Agencies.Add(new Agency { Name = "Seva Home Agency", City = "Delhi NCR", HourlyRate = 250, LiveInDayRate = 1800, KycStatus = KycStatus.Passed, Gstin = "07AABCU9603R1ZM", Pan = "AABCU9603R" });
        if (!await db.Hospitals.AnyAsync())
            db.Hospitals.Add(new HospitalOrg { Name = "NCR General Hospital", City = "Delhi NCR", KycStatus = KycStatus.Passed, Gstin = "07AABCU9603R1ZM", Pan = "AABCU9603R" });
        await db.SaveChangesAsync();

        var family = await db.Families.FirstAsync(f => f.UserId == familyUser.Id);
        var agency = await db.Agencies.FirstAsync();
        var hospital = await db.Hospitals.FirstAsync();
        if (agency.KycStatus != KycStatus.Passed) agency.KycStatus = KycStatus.Passed;
        if (hospital.KycStatus != KycStatus.Passed) hospital.KycStatus = KycStatus.Passed;
        await db.SaveChangesAsync();

        if (!await db.Branches.AnyAsync())
            db.Branches.Add(new Branch { AgencyId = agency.Id, Name = "South Delhi", City = "Delhi NCR" });

        async Task EnsureCaregiver(ApplicationUser user, CaregiverKind kind, int? agencyId, KycStatus kyc, decimal hourly, int? hospitalOrgId = null)
        {
            if (await db.Caregivers.AnyAsync(c => c.UserId == user.Id)) return;
            db.Caregivers.Add(new CaregiverProfile
            {
                UserId = user.Id, Phone = user.PhoneNumber ?? "", City = "Delhi NCR", Kind = kind,
                AgencyId = agencyId, HospitalOrgId = hospitalOrgId, KycStatus = kyc, HourlyRate = hourly, LiveInDayRate = hourly * 6, Years = 5,
                Languages = "Hindi, English", LiveInOk = true,
                Aadhaar = AadhaarCheck.FromLast4("0001"), IdKind = IdentityKind.Aadhaar, AadhaarConsent = true,
                CouncilNumber = CareKinds.IsClinical(kind) ? "DEL-NUR-1001" : null
            });
        }

        await EnsureCaregiver(nurseUser, CaregiverKind.Nurse, null, KycStatus.Passed, 400);
        await EnsureCaregiver(att1User, CaregiverKind.Attendant, agency.Id, KycStatus.Passed, 220);
        await EnsureCaregiver(att2User, CaregiverKind.Attendant, agency.Id, KycStatus.Passed, 220);
        await EnsureCaregiver(agencyUser, CaregiverKind.Attendant, agency.Id, KycStatus.Pending, 0);
        await EnsureCaregiver(hospNurseUser, CaregiverKind.Nurse, null, KycStatus.Passed, 350, hospital.Id);
        if (!await db.HospitalCoordinators.AnyAsync(h => h.UserId == hospitalUser.Id))
            db.HospitalCoordinators.Add(new HospitalCoordinator { UserId = hospitalUser.Id, HospitalOrgId = hospital.Id, Phone = "9811100006" });
        await db.SaveChangesAsync();

        if (!await db.Elders.AnyAsync())
        {
            db.Elders.Add(new Elder
            {
                FamilyId = family.Id, FullName = "Om Prakash Mehra", Age = 78, Gender = "Male",
                Address = "12 Green Park", City = "Delhi NCR", Conditions = "Hypertension, mild dementia",
                EmergencyContact = "9811100001", ConsentHealth = true
            });
            await db.SaveChangesAsync();
        }

        var elder = await db.Elders.FirstAsync();
        if (!await db.HospitalElderShares.AnyAsync(s => s.ElderId == elder.Id && s.HospitalOrgId == hospital.Id))
            db.HospitalElderShares.Add(new HospitalElderShare { ElderId = elder.Id, HospitalOrgId = hospital.Id });
        foreach (var row in await db.Caregivers.Where(c => c.Aadhaar.Last4 != null && c.Aadhaar.Last4.Length == 12).ToListAsync())
            row.Aadhaar.Last4 = row.Aadhaar.Last4![^4..];
        foreach (var row in await db.Elders.Where(e => e.Aadhaar.Last4 != null && e.Aadhaar.Last4.Length == 12).ToListAsync())
            row.Aadhaar.Last4 = row.Aadhaar.Last4![^4..];
        foreach (var row in await db.Caregivers.Where(c => (c.Kind == CaregiverKind.Nurse || c.Kind == CaregiverKind.Physio) && c.CouncilNumber == null).ToListAsync())
            row.CouncilNumber = "DEL-NUR-1001";
        await db.SaveChangesAsync();
        foreach (var cg in await db.Caregivers.Where(c => c.KycStatus == KycStatus.Passed).ToListAsync())
        {
            if (!await db.KycDocuments.AnyAsync(d => d.CaregiverId == cg.Id && d.Kind == "Police"))
                db.KycDocuments.Add(new KycDocument { CaregiverId = cg.Id, Kind = "Police", Label = "Police verification letter" });
            if (!await db.ReviewerChecks.AnyAsync(c => c.SubjectKind == ReviewerSubjects.Caregiver && c.SubjectId == cg.Id && c.CheckKind == ReviewerCheckKinds.Police))
                db.ReviewerChecks.Add(new ReviewerCheck { SubjectKind = ReviewerSubjects.Caregiver, SubjectId = cg.Id, CheckKind = ReviewerCheckKinds.Police, Matched = true, Note = "Demo police letter on file" });
        }
        await db.SaveChangesAsync();
        if (string.IsNullOrEmpty(elder.UserId))
        {
            elder.UserId = elderUser.Id;
            elder.ConsentPhotos = true;
            await db.SaveChangesAsync();
        }
        if (string.IsNullOrEmpty(elder.Gender))
        {
            elder.Gender = "Male";
            await db.SaveChangesAsync();
        }
        var nurse = await db.Caregivers.FirstAsync(c => c.UserId == nurseUser.Id);
        var att1 = await db.Caregivers.FirstAsync(c => c.UserId == att1User.Id);
        if (!await db.Episodes.AnyAsync())
        {
            var start = IndiaTime.Today.AddDays(-10);
            var episode = new CareEpisode { ElderId = elder.Id, AgencyId = agency.Id, StartDate = start, PlanTemplate = "dementia", PlanNotes = "Assist meals and evening walk.", HospitalOrgId = hospital.Id };
            db.Episodes.Add(episode);
            await db.SaveChangesAsync();
            db.HospitalPackets.Add(new HospitalPacket { EpisodeId = episode.Id, Diagnosis = "Post-discharge observation", Meds = "Amlodipine 5mg morning", FollowUpOn = start.AddDays(14) });
            db.Assignments.Add(new Assignment { EpisodeId = episode.Id, CaregiverId = nurse.Id, StartedAt = start });
            var shiftStart = DateTime.UtcNow.AddHours(2);
            var shift = new Shift { EpisodeId = episode.Id, CaregiverId = nurse.Id, SlotStart = shiftStart, SlotEnd = shiftStart.AddHours(8) };
            db.Shifts.Add(shift);
            await db.SaveChangesAsync();
            db.Visits.Add(new Visit { ShiftId = shift.Id, Status = VisitStatus.Scheduled });
            db.CareLogs.Add(new CareLog { EpisodeId = episode.Id, LogDate = IndiaTime.Today.AddDays(-1), ComfortScore = 4, Meals = "Lunch taken", Mobility = "Walked in corridor" });
            db.VitalLogs.Add(new VitalLog { EpisodeId = episode.Id, LogDate = IndiaTime.Today.AddDays(-1), Systolic = 130, Diastolic = 80, Pulse = 72 });
            db.Invoices.Add(new Invoice
            {
                EpisodeId = episode.Id, CaregiverId = nurse.Id, Number = "SS-SEED-0001",
                PeriodStart = start, PeriodEnd = start.AddDays(7), HoursOrDays = 8, RateSnapshot = 400,
                SubTotal = 3200, Tax = 0, Total = 3200, PaymentStatus = PaymentStatus.Unpaid
            });
            await db.SaveChangesAsync();
        }

        var liveEpisode = await db.Episodes.FirstAsync();
        if (liveEpisode.AgencyId is null)
        {
            liveEpisode.AgencyId = agency.Id;
            await db.SaveChangesAsync();
        }
        if (!await db.Shifts.AnyAsync(s => s.CaregiverId == att1.Id))
        {
            var start = DateTime.UtcNow.AddHours(5);
            db.Shifts.Add(new Shift { EpisodeId = liveEpisode.Id, CaregiverId = att1.Id, SlotStart = start, SlotEnd = start.AddHours(8) });
            await db.SaveChangesAsync();
        }
    }

    private static async Task SeedStagingAccountsAsync(UserManager<ApplicationUser> users, AppDbContext db, IConfiguration config)
    {
        var password = RequiredSeed(config, "Seed:StagingPassword");
        async Task<ApplicationUser> Ensure(string email, string fullName, string phone, string role)
        {
            var user = await users.FindByEmailAsync(email);
            if (user is null)
            {
                user = new ApplicationUser { UserName = email, Email = email, FullName = fullName, PhoneNumber = phone, EmailConfirmed = true, LockoutEnabled = true, WhatsAppOptOut = true, AcceptedTermsAt = DateTime.UtcNow };
                var result = await users.CreateAsync(user, password);
                if (!result.Succeeded)
                    throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
                await users.AddToRoleAsync(user, role);
            }
            else if (!await users.IsInRoleAsync(user, role))
                await users.AddToRoleAsync(user, role);
            return user;
        }

        var familyUser = await Ensure("vapt-family@aaosaharabane.test", "VAPT Family", "9700000001", AppRoles.Family);
        var nurseUser = await Ensure("vapt-nurse@aaosaharabane.test", "VAPT Nurse", "9700000002", AppRoles.Caregiver);
        var agencyUser = await Ensure("vapt-agency@aaosaharabane.test", "VAPT Agency", "9700000003", AppRoles.AgencyAdmin);
        var hospitalUser = await Ensure("vapt-hospital@aaosaharabane.test", "VAPT Hospital", "9700000004", AppRoles.HospitalCoordinator);
        var adminUser = await Ensure("vapt-admin@aaosaharabane.test", "VAPT Admin", "9700000005", AppRoles.PlatformAdmin);
        var verifierUser = await Ensure("vapt-verifier@aaosaharabane.test", "VAPT Verifier", "9700000006", AppRoles.PlatformVerifier);
        var elderUser = await Ensure("vapt-elder@aaosaharabane.test", "VAPT Elder", "9700000007", AppRoles.Elder);
        _ = adminUser;
        _ = verifierUser;

        if (!await db.Families.AnyAsync(f => f.UserId == familyUser.Id))
            db.Families.Add(new FamilyProfile { UserId = familyUser.Id, Phone = "9700000001", City = "Delhi NCR" });
        if (!await db.Agencies.AnyAsync(a => a.Name == "VAPT Agency"))
            db.Agencies.Add(new Agency { Name = "VAPT Agency", City = "Delhi NCR", HourlyRate = 250, LiveInDayRate = 1800, KycStatus = KycStatus.Passed, Gstin = "07AABCU9603R1ZM", Pan = "AABCU9603R" });
        if (!await db.Hospitals.AnyAsync(h => h.Name == "VAPT Hospital"))
            db.Hospitals.Add(new HospitalOrg { Name = "VAPT Hospital", City = "Delhi NCR", KycStatus = KycStatus.Passed, Gstin = "07AABCU9603R1ZM", Pan = "AABCU9603R" });
        await db.SaveChangesAsync();

        var family = await db.Families.FirstAsync(f => f.UserId == familyUser.Id);
        var agency = await db.Agencies.FirstAsync(a => a.Name == "VAPT Agency");
        var hospital = await db.Hospitals.FirstAsync(h => h.Name == "VAPT Hospital");
        if (!await db.Caregivers.AnyAsync(c => c.UserId == nurseUser.Id))
            db.Caregivers.Add(new CaregiverProfile { UserId = nurseUser.Id, Phone = "9700000002", City = "Delhi NCR", Kind = CaregiverKind.Nurse, KycStatus = KycStatus.Passed, HourlyRate = 400, Years = 5, Languages = "Hindi, English" });
        if (!await db.Caregivers.AnyAsync(c => c.UserId == agencyUser.Id))
            db.Caregivers.Add(new CaregiverProfile { UserId = agencyUser.Id, Phone = "9700000003", City = "Delhi NCR", Kind = CaregiverKind.Attendant, AgencyId = agency.Id, KycStatus = KycStatus.Passed, HourlyRate = 0 });
        if (!await db.HospitalCoordinators.AnyAsync(h => h.UserId == hospitalUser.Id))
            db.HospitalCoordinators.Add(new HospitalCoordinator { UserId = hospitalUser.Id, HospitalOrgId = hospital.Id, Phone = "9700000004" });
        if (!await db.Elders.AnyAsync(e => e.UserId == elderUser.Id))
            db.Elders.Add(new Elder { FamilyId = family.Id, UserId = elderUser.Id, FullName = "VAPT Elder", Age = 78, Gender = "Male", Address = "Staging", City = "Delhi NCR", EmergencyContact = "9700000001", ConsentHealth = true });
        await db.SaveChangesAsync();
    }

    private static async Task SeedRegisterRolesAsync(AppDbContext db)
    {
        var wanted = new (string Code, string Name, int Order)[]
        {
            ("caregiver", "Independent caregiver", 1),
            ("hospital", "Hospital", 2),
            ("agency", "Agency", 3),
            ("family", "Family", 4),
            ("elder", "Elder", 5)
        };
        var existing = await db.RegisterRoles.Select(r => r.Code).ToListAsync();
        foreach (var row in wanted.Where(w => !existing.Contains(w.Code)))
            db.RegisterRoles.Add(new RegisterRole { Code = row.Code, DisplayName = row.Name, SortOrder = row.Order, IsActive = true });
        if (db.ChangeTracker.HasChanges())
            await db.SaveChangesAsync();
    }

    private static async Task SeedIndiaGeoAsync(AppDbContext db)
    {
        var india = await db.Countries.FirstOrDefaultAsync(c => c.Iso2 == "IN");
        if (india is null)
        {
            india = new Country { Name = "India", Iso2 = "IN" };
            db.Countries.Add(india);
            await db.SaveChangesAsync();
        }

        using var stream = Assembly.GetExecutingAssembly()
            .GetManifestResourceStream("SevaSetu.Infrastructure.Data.india-states-districts.json")
            ?? throw new InvalidOperationException("India geo seed file is missing.");
        var pack = await JsonSerializer.DeserializeAsync<IndiaGeoFile>(stream, new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
            ?? throw new InvalidOperationException("India geo seed file is empty.");

        var existingStates = await db.States.Where(s => s.CountryId == india.Id).ToListAsync();
        foreach (var row in pack.States)
        {
            var name = row.State.Trim();
            var state = existingStates.FirstOrDefault(s => s.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
            if (state is null)
            {
                state = new State { CountryId = india.Id, Name = name, Code = StateCode(name) };
                db.States.Add(state);
                await db.SaveChangesAsync();
                existingStates.Add(state);
            }
            var have = await db.Districts.Where(d => d.StateId == state.Id).Select(d => d.Name).ToListAsync();
            foreach (var districtName in row.Districts.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                var trimmed = districtName.Trim();
                if (have.Any(h => h.Equals(trimmed, StringComparison.OrdinalIgnoreCase))) continue;
                db.Districts.Add(new District { StateId = state.Id, Name = trimmed });
                have.Add(trimmed);
            }
        }
        if (db.ChangeTracker.HasChanges())
            await db.SaveChangesAsync();
    }

    private static string RequiredSeed(IConfiguration config, string key) =>
        config[key] ?? throw new InvalidOperationException($"{key} is required when Seed:DemoUsers is true.");

    private static string StateCode(string name) =>
        Codes.TryGetValue(name.Trim(), out var code) ? code : name.Replace(" ", "")[..Math.Min(3, name.Replace(" ", "").Length)].ToUpperInvariant();

    private static readonly Dictionary<string, string> Codes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Andhra Pradesh"] = "AP", ["Arunachal Pradesh"] = "AR", ["Assam"] = "AS", ["Bihar"] = "BR",
        ["Chhattisgarh"] = "CG", ["Goa"] = "GA", ["Gujarat"] = "GJ", ["Haryana"] = "HR",
        ["Himachal Pradesh"] = "HP", ["Jharkhand"] = "JH", ["Karnataka"] = "KA", ["Kerala"] = "KL",
        ["Madhya Pradesh"] = "MP", ["Maharashtra"] = "MH", ["Manipur"] = "MN", ["Meghalaya"] = "ML",
        ["Mizoram"] = "MZ", ["Nagaland"] = "NL", ["Odisha"] = "OD", ["Punjab"] = "PB",
        ["Rajasthan"] = "RJ", ["Sikkim"] = "SK", ["Tamil Nadu"] = "TN", ["Telangana"] = "TS",
        ["Tripura"] = "TR", ["Uttar Pradesh"] = "UP", ["Uttarakhand"] = "UK", ["West Bengal"] = "WB",
        ["Andaman and Nicobar Islands"] = "AN", ["Chandigarh"] = "CH", ["Dadra and Nagar Haveli"] = "DN",
        ["Dadra and Nagar Haveli and Daman and Diu"] = "DH", ["Daman and Diu"] = "DD",
        ["Delhi"] = "DL", ["Jammu and Kashmir"] = "JK", ["Ladakh"] = "LA", ["Lakshadweep"] = "LD",
        ["Puducherry"] = "PY"
    };

    private sealed class IndiaGeoFile
    {
        public List<IndiaStateRow> States { get; set; } = new();
    }

    private sealed class IndiaStateRow
    {
        public string State { get; set; } = "";
        public List<string> Districts { get; set; } = new();
    }
}
