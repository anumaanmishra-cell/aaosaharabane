using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SevaSetu.Application.Dtos;
using SevaSetu.Application.Services;

namespace SevaSetu.Api.Controllers;

[ApiController]
[AllowAnonymous]
public class LookupController(LookupService lookup) : ControllerBase
{
    [HttpGet("api/v1/register-roles")]
    public async Task<ActionResult<List<RegisterRoleDto>>> RegisterRoles(CancellationToken ct)
        => Ok(await lookup.RegisterRolesAsync(ct));

    [HttpGet("api/v1/geo/countries")]
    public async Task<ActionResult<List<GeoCountryDto>>> Countries(CancellationToken ct)
        => Ok(await lookup.CountriesAsync(ct));

    [HttpGet("api/v1/geo/states")]
    public async Task<ActionResult<List<GeoStateDto>>> States([FromQuery] int countryId, CancellationToken ct)
        => Ok(await lookup.StatesAsync(countryId, ct));

    [HttpGet("api/v1/geo/districts")]
    public async Task<ActionResult<List<GeoDistrictDto>>> Districts([FromQuery] int stateId, CancellationToken ct)
        => Ok(await lookup.DistrictsAsync(stateId, ct));
}
