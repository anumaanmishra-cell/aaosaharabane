using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SevaSetu.Application.Dtos;
using SevaSetu.Application.Services;

namespace SevaSetu.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
[EnableRateLimiting("auth")]
public class AuthController(AuthService auth, IWebHostEnvironment env) : ControllerBase
{
    [HttpPost("register-family")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Family(RegisterFamilyRequest req, CancellationToken ct)
        => Issued(await auth.RegisterFamilyAsync(req, ct));

    [HttpPost("register-caregiver")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Caregiver(RegisterCaregiverRequest req, CancellationToken ct)
        => Issued(await auth.RegisterCaregiverAsync(req, ct));

    [HttpPost("register-agency")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Agency(RegisterAgencyRequest req, CancellationToken ct)
        => Issued(await auth.RegisterAgencyAsync(req, ct));

    [HttpPost("register-hospital")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Hospital(RegisterHospitalRequest req, CancellationToken ct)
        => Issued(await auth.RegisterHospitalAsync(req, ct));

    [HttpPost("register-elder")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Elder(RegisterElderRequest req, CancellationToken ct)
        => Issued(await auth.RegisterElderAsync(req, ct));

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Login(AuthRequest req) => Issued(await auth.LoginAsync(req));

    [HttpPost("login-phone")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> LoginPhone(LoginByPhoneRequest req) => Issued(await auth.LoginByPhoneAsync(req));

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Refresh([FromBody] RefreshRequest? req, CancellationToken ct)
    {
        var token = string.IsNullOrWhiteSpace(req?.RefreshToken) ? Request.Cookies[AuthCookies.Refresh] : req.RefreshToken;
        if (string.IsNullOrWhiteSpace(token)) return Unauthorized();
        return Issued(await auth.RefreshAsync(token, ct));
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout([FromBody] RefreshRequest? req, CancellationToken ct)
    {
        var token = string.IsNullOrWhiteSpace(req?.RefreshToken) ? Request.Cookies[AuthCookies.Refresh] : req.RefreshToken;
        await auth.LogoutAsync(token, User.FindFirstValue(ClaimTypes.NameIdentifier), ct);
        AuthCookies.Clear(Response, Request.IsHttps, env.IsDevelopment());
        return Ok(new { message = "Logged out" });
    }

    ActionResult<AuthResponse> Issued(AuthResponse result)
    {
        AuthCookies.Set(Response, result.RefreshToken, Request.IsHttps, env.IsDevelopment());
        return Ok(result with { RefreshToken = "" });
    }
}
