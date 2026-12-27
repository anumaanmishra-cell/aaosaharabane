using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SevaSetu.Application.Dtos;
using SevaSetu.Application.Services;
using SevaSetu.Domain;

namespace SevaSetu.Api.Controllers;

[ApiController]
[Route("api/v1")]
public class VisitController(VisitService visit, IConfiguration config) : ControllerBase
{
    [HttpGet("directory/caregivers")]
    [Authorize]
    public async Task<ActionResult<List<DirectoryCaregiverDto>>> Caregivers([FromQuery] string? city, [FromQuery] CaregiverKind? kind, [FromQuery] string? q, CancellationToken ct)
        => Ok(await visit.SearchCaregiversAsync(city, kind, q, ct));
    [HttpGet("directory/agencies")]
    [Authorize]
    public async Task<ActionResult<List<DirectoryAgencyDto>>> Agencies([FromQuery] string? city, [FromQuery] string? q, CancellationToken ct)
        => Ok(await visit.SearchAgenciesAsync(city, q, ct));
    [HttpGet("family/elders")]
    [Authorize(Roles = AppRoles.Family)]
    public async Task<ActionResult<List<ElderDto>>> Elders(CancellationToken ct) => Ok(await visit.MyEldersAsync(ct));
    [HttpPost("family/elders")]
    [Authorize(Roles = AppRoles.Family)]
    public async Task<ActionResult<ElderDto>> AddElder(ElderRequest req, CancellationToken ct) => Ok(await visit.AddElderAsync(req, ct));
    [HttpPut("family/elders/{id:int}/consent")]
    [Authorize(Roles = AppRoles.Family)]
    public async Task<ActionResult<ElderDto>> Consent(int id, ConsentRequest req, CancellationToken ct) => Ok(await visit.SetElderConsentAsync(id, req, ct));
    [HttpGet("episodes/{id:int}/caregivers")]
    [Authorize]
    public async Task<ActionResult<List<CaregiverCardDto>>> EpisodeCaregivers(int id, CancellationToken ct) => Ok(await visit.EpisodeCaregiversAsync(id, ct));
    [HttpGet("episodes/{id:int}/caregivers/{caregiverId:int}/photo")]
    [Authorize]
    public async Task<IActionResult> CaregiverPhoto(int id, int caregiverId, CancellationToken ct)
    {
        var (content, type) = await visit.OpenCaregiverPhotoAsync(id, caregiverId, ct);
        return SafeFiles.Result(this, content, type, SafeFiles.NameFor(type, $"caregiver-{caregiverId}"), false);
    }
    [HttpPost("family/requests")]
    [Authorize(Roles = AppRoles.Family)]
    public async Task<ActionResult<CareRequestDto>> RequestCare(CreateCareRequest req, CancellationToken ct)
        => Ok(await visit.CreateRequestAsync(req, ct));
    [HttpGet("requests")]
    [Authorize]
    public async Task<ActionResult<List<CareRequestDto>>> Inbox(CancellationToken ct) => Ok(await visit.InboxAsync(ct));
    [HttpPost("requests/{id:int}/respond")]
    [Authorize(Roles = $"{AppRoles.Caregiver},{AppRoles.AgencyAdmin}")]
    public async Task<IActionResult> Respond(int id, [FromQuery] bool accept, [FromQuery] int? staffCaregiverId, CancellationToken ct)
    {
        await visit.RespondRequestAsync(id, accept, staffCaregiverId, ct);
        return Ok(new { message = "Updated" });
    }
    [HttpGet("episodes")]
    [Authorize]
    public async Task<ActionResult<List<EpisodeDto>>> Episodes(CancellationToken ct) => Ok(await visit.EpisodesAsync(ct));
    [HttpGet("episodes/{id:int}")]
    [Authorize]
    public async Task<ActionResult<EpisodeDto>> Episode(int id, CancellationToken ct) => Ok(await visit.GetEpisodeAsync(id, ct));
    [HttpPut("episodes/{id:int}/plan")]
    [Authorize]
    public async Task<IActionResult> Plan(int id, UpdatePlanRequest req, CancellationToken ct)
    {
        await visit.UpdatePlanAsync(id, req, ct);
        return Ok();
    }
    [HttpGet("shifts")]
    [Authorize]
    public async Task<ActionResult<List<ShiftDto>>> Shifts([FromQuery] int? episodeId, CancellationToken ct)
        => Ok(await visit.ShiftsAsync(episodeId, ct));
    [HttpPost("shifts/{id:int}/check-in")]
    [Authorize(Roles = AppRoles.Caregiver)]
    public async Task<IActionResult> CheckIn(int id, CheckInRequest req, CancellationToken ct)
    {
        await visit.CheckInAsync(id, req.Note, ct);
        return Ok();
    }
    [HttpPost("shifts/{id:int}/check-out")]
    [Authorize(Roles = AppRoles.Caregiver)]
    public async Task<IActionResult> CheckOut(int id, CheckInRequest req, CancellationToken ct)
    {
        await visit.CheckOutAsync(id, req.Note, ct);
        return Ok();
    }
    [HttpPost("shifts/{id:int}/no-show")]
    [Authorize(Roles = $"{AppRoles.Family},{AppRoles.AgencyAdmin}")]
    public async Task<IActionResult> NoShow(int id, CancellationToken ct)
    {
        await visit.MarkNoShowAsync(id, ct);
        return Ok();
    }
    [HttpPost("shifts/{id:int}/replace")]
    [Authorize(Roles = AppRoles.AgencyAdmin)]
    public async Task<IActionResult> Replace(int id, ReplaceShiftRequest req, CancellationToken ct)
    {
        await visit.ReplaceShiftAsync(id, req.NewCaregiverId, ct);
        return Ok();
    }
    [HttpPost("calendar/block")]
    [Authorize(Roles = AppRoles.Caregiver)]
    public async Task<IActionResult> Block(BlockCalendarRequest req, CancellationToken ct)
    {
        await visit.BlockCalendarAsync(req, ct);
        return Ok();
    }
    [HttpGet("calendar/blocks")]
    [Authorize(Roles = AppRoles.Caregiver)]
    public async Task<ActionResult<List<CalendarBlockDto>>> Blocks(CancellationToken ct) => Ok(await visit.CalendarBlocksAsync(ct));
    [HttpPost("episodes/{id:int}/log")]
    [Authorize]
    public async Task<IActionResult> Log(int id, SaveCareLogRequest req, CancellationToken ct)
    {
        await visit.SaveLogAsync(id, req, ct);
        return Ok();
    }
    [HttpGet("episodes/{id:int}/logs")]
    [Authorize]
    public async Task<ActionResult<List<CareLogDto>>> Logs(int id, CancellationToken ct) => Ok(await visit.LogsAsync(id, ct));
    [HttpPost("episodes/{id:int}/vitals")]
    [Authorize]
    public async Task<IActionResult> VitalsSave(int id, SaveVitalRequest req, CancellationToken ct)
    {
        await visit.SaveVitalAsync(id, req, ct);
        return Ok();
    }
    [HttpGet("episodes/{id:int}/vitals")]
    [Authorize]
    public async Task<ActionResult<List<VitalDto>>> Vitals(int id, CancellationToken ct) => Ok(await visit.VitalsAsync(id, ct));
    [HttpPost("episodes/{id:int}/adl")]
    [Authorize]
    public async Task<IActionResult> Adl(int id, AddAdlRequest req, CancellationToken ct)
    {
        await visit.AddAdlAsync(id, req.Activity, ct);
        return Ok();
    }
    [HttpGet("episodes/{id:int}/adl")]
    [Authorize]
    public async Task<ActionResult<List<AdlDto>>> AdlList(int id, CancellationToken ct) => Ok(await visit.AdlAsync(id, ct));
    [HttpPost("episodes/{id:int}/mar")]
    [Authorize]
    public async Task<IActionResult> Mar(int id, AddMarRequest req, CancellationToken ct)
    {
        await visit.AddMarAsync(id, req, ct);
        return Ok();
    }
    [HttpGet("episodes/{id:int}/mar")]
    [Authorize]
    public async Task<ActionResult<List<MarDto>>> MarList(int id, CancellationToken ct) => Ok(await visit.MarAsync(id, ct));
    [HttpPost("episodes/{id:int}/incidents")]
    [Authorize]
    public async Task<IActionResult> Incident(int id, AddIncidentRequest req, CancellationToken ct)
    {
        await visit.AddIncidentAsync(id, req, ct);
        return Ok();
    }
    [HttpGet("episodes/{id:int}/incidents")]
    [Authorize]
    public async Task<ActionResult<List<IncidentDto>>> Incidents(int id, CancellationToken ct) => Ok(await visit.IncidentsAsync(id, ct));
    [HttpPost("elders/{id:int}/sos")]
    [Authorize]
    public async Task<IActionResult> Sos(int id, SosDto req, CancellationToken ct)
    {
        await visit.SosAsync(id, req.Ok, ct);
        return Ok();
    }
    [HttpGet("family/sos")]
    [Authorize(Roles = AppRoles.Family)]
    public async Task<ActionResult<List<SosEventDto>>> FamilySos(CancellationToken ct) => Ok(await visit.FamilySosAsync(ct));
    [HttpGet("desk/sos")]
    [Authorize(Roles = $"{AppRoles.AgencyAdmin},{AppRoles.HospitalCoordinator}")]
    public async Task<ActionResult<List<SosEventDto>>> DeskSos(CancellationToken ct) => Ok(await visit.DeskSosAsync(ct));
    [HttpGet("desk/incidents")]
    [Authorize(Roles = $"{AppRoles.AgencyAdmin},{AppRoles.HospitalCoordinator}")]
    public async Task<ActionResult<List<IncidentDto>>> DeskIncidents(CancellationToken ct) => Ok(await visit.DeskIncidentsAsync(ct));
    [HttpGet("me/elder")]
    [Authorize(Roles = AppRoles.Elder)]
    public async Task<ActionResult<ElderMeDto>> MeElder(CancellationToken ct) => Ok(await visit.MyElderHomeAsync(ct));
    [HttpPost("episodes/{id:int}/rate")]
    [Authorize(Roles = $"{AppRoles.Family},{AppRoles.Elder}")]
    public async Task<IActionResult> Rate(int id, RateRequest req, CancellationToken ct)
    {
        await visit.RateAsync(id, req, ct);
        return Ok();
    }
    [HttpGet("episodes/{id:int}/ratings")]
    [Authorize]
    public async Task<ActionResult<List<RatingDto>>> Ratings(int id, CancellationToken ct) => Ok(await visit.RatingsAsync(id, ct));
    [HttpGet("me/whatsapp-opt-out")]
    [Authorize]
    public async Task<ActionResult<WhatsAppOptOutDto>> GetOptOut(CancellationToken ct) => Ok(await visit.GetWhatsAppOptOutAsync(ct));
    [HttpPut("me/whatsapp-opt-out")]
    [Authorize]
    public async Task<ActionResult<WhatsAppOptOutDto>> OptOut([FromQuery] bool optOut, CancellationToken ct)
        => Ok(await visit.OptOutWhatsAppAsync(optOut, ct));
    [HttpPost("me/push")]
    [Authorize]
    public async Task<IActionResult> Push(PushSubscribeRequest req, CancellationToken ct)
    {
        await visit.SubscribePushAsync(req, ct);
        return Ok();
    }
    [HttpGet("me/push/vapid")]
    [Authorize]
    public ActionResult<VapidPublicDto> Vapid()
    {
        var key = config["Vapid:PublicKey"];
        return Ok(new VapidPublicDto(string.IsNullOrWhiteSpace(key) ? null : key));
    }
    [HttpGet("hospitals")]
    [Authorize(Roles = AppRoles.Family)]
    public async Task<ActionResult<List<HospitalPickDto>>> Hospitals(CancellationToken ct) => Ok(await visit.PassedHospitalsAsync(ct));
    [HttpPost("family/share-hospital")]
    [Authorize(Roles = AppRoles.Family)]
    public async Task<IActionResult> ShareHospital(ShareHospitalRequest req, CancellationToken ct)
    {
        await visit.ShareHospitalAsync(req, ct);
        return Ok();
    }
    [HttpGet("agency/branches")]
    [Authorize(Roles = AppRoles.AgencyAdmin)]
    public async Task<ActionResult<List<BranchDto>>> Branches(CancellationToken ct) => Ok(await visit.BranchesAsync(ct));
    [HttpPost("agency/branches")]
    [Authorize(Roles = AppRoles.AgencyAdmin)]
    public async Task<IActionResult> AddBranch(BranchRequest req, CancellationToken ct)
    {
        await visit.AddBranchAsync(req, ct);
        return Ok();
    }
    [HttpGet("agency/staff")]
    [Authorize(Roles = AppRoles.AgencyAdmin)]
    public async Task<ActionResult<List<StaffDto>>> Staff(CancellationToken ct) => Ok(await visit.StaffAsync(ct));
    [HttpGet("agency/occupancy")]
    [Authorize(Roles = AppRoles.AgencyAdmin)]
    public async Task<ActionResult<OccupancyDto>> Occupancy(CancellationToken ct) => Ok(await visit.OccupancyAsync(ct));
    [HttpPost("agency/consumables")]
    [Authorize(Roles = AppRoles.AgencyAdmin)]
    public async Task<IActionResult> Consumable(ConsumableRequest req, CancellationToken ct)
    {
        await visit.AddConsumableAsync(req, ct);
        return Ok();
    }
    [HttpGet("agency/consumables")]
    [Authorize(Roles = AppRoles.AgencyAdmin)]
    public async Task<ActionResult<List<ConsumableDto>>> Consumables(CancellationToken ct) => Ok(await visit.ConsumablesAsync(ct));
    [HttpPost("episodes/{id:int}/photos")]
    [Authorize]
    [RequestSizeLimit(5_000_000)]
    public async Task<ActionResult<PhotoDto>> UploadPhoto(int id, IFormFile file, [FromForm] string kind, CancellationToken ct)
    {
        if (file is null || file.Length == 0) return BadRequest(new { error = "Choose a photo." });
        await using var stream = file.OpenReadStream();
        return Ok(await visit.UploadEpisodePhotoAsync(id, stream, file.ContentType ?? "image/jpeg", kind, ct));
    }
    [HttpGet("episodes/{id:int}/photos")]
    [Authorize]
    public async Task<ActionResult<List<PhotoDto>>> Photos(int id, CancellationToken ct) => Ok(await visit.PhotosAsync(id, ct));
    [HttpGet("photos/{id:int}")]
    [Authorize]
    public async Task<IActionResult> PhotoFile(int id, CancellationToken ct)
    {
        var (content, type) = await visit.OpenPhotoAsync(id, ct);
        return SafeFiles.Result(this, content, type, SafeFiles.NameFor(type, $"photo-{id}"), false);
    }
    [HttpPost("hospital/packet")]
    [Authorize(Roles = AppRoles.HospitalCoordinator)]
    public async Task<IActionResult> Packet(HospitalPacketRequest req, CancellationToken ct)
    {
        await visit.HospitalStartAsync(req, ct);
        return Ok();
    }
    [HttpGet("episodes/{id:int}/wounds")]
    [Authorize]
    public async Task<ActionResult<List<WoundNoteDto>>> Wounds(int id, CancellationToken ct) => Ok(await visit.WoundNotesAsync(id, ct));
    [HttpPost("episodes/{id:int}/wounds")]
    [Authorize]
    public async Task<IActionResult> Wound(int id, WoundNoteRequest req, CancellationToken ct)
    {
        await visit.AddWoundNoteAsync(id, req.Note, ct);
        return Ok();
    }
    [HttpGet("episodes/{id:int}/packet")]
    [Authorize]
    public async Task<ActionResult<HospitalPacketDto?>> PacketView(int id, CancellationToken ct) => Ok(await visit.PacketAsync(id, ct));
    [HttpGet("episodes/{id:int}/packet/file")]
    [Authorize]
    public async Task<IActionResult> PacketFile(int id, CancellationToken ct)
    {
        var (content, type) = await visit.OpenDischargeFileAsync(id, ct);
        return SafeFiles.Result(this, content, type, SafeFiles.NameFor(type, $"packet-{id}"), false);
    }
    [HttpPost("hospital/packet/file")]
    [Authorize(Roles = AppRoles.HospitalCoordinator)]
    [RequestSizeLimit(5_000_000)]
    public async Task<IActionResult> PacketUpload([FromForm] int elderId, IFormFile file, CancellationToken ct)
    {
        if (file is null || file.Length == 0) return BadRequest(new { error = "Choose a discharge file." });
        await using var stream = file.OpenReadStream();
        await visit.SaveDischargeFileAsync(elderId, stream, ct);
        return Ok();
    }
    [HttpGet("family/notices")]
    [Authorize(Roles = AppRoles.Family)]
    public async Task<ActionResult<List<FamilyNoticeDto>>> Notices(CancellationToken ct) => Ok(await visit.FamilyNoticesAsync(ct));
    [HttpPost("mar/{id:int}/taken")]
    [Authorize(Roles = AppRoles.Elder)]
    public async Task<IActionResult> Taken(int id, CancellationToken ct)
    {
        await visit.MarkMarTakenAsync(id, ct);
        return Ok();
    }
    [HttpGet("hospital/visits")]
    [Authorize(Roles = AppRoles.HospitalCoordinator)]
    public async Task<ActionResult<List<VisitDto>>> HospitalVisits(CancellationToken ct)
        => Ok(await visit.HospitalVisitsAsync(ct));
}
