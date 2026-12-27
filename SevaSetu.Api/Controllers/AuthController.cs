using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SevaSetu.Application.Dtos;
using SevaSetu.Application.Services;
using SevaSetu.Domain;

namespace SevaSetu.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
[EnableRateLimiting("auth")]
public class AuthController(AuthService auth, IWebHostEnvironment env, IConfiguration config) : ControllerBase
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

    [HttpPost("admin-otp")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> AdminOtp(AdminOtpRequest req, CancellationToken ct) => Issued(await auth.CompleteAdminOtpAsync(req, ct));

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    public async Task<ActionResult<ForgotPasswordResponse>> Forgot(ForgotPasswordRequest req, CancellationToken ct)
        => Ok(await auth.ForgotPasswordAsync(req, ct));

    [HttpPost("reset-password")]
    [AllowAnonymous]
    public async Task<IActionResult> Reset(ResetPasswordRequest req, CancellationToken ct)
    {
        await auth.ResetPasswordAsync(req, ct);
        return Ok(new { message = "Password updated. Log in with the new password." });
    }

    [HttpPost("login-phone")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> LoginPhone(LoginByPhoneRequest req) => Issued(await auth.LoginByPhoneAsync(req));

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Refresh([FromBody] RefreshRequest? req, CancellationToken ct)
    {
        RequireSiteOrigin();
        var token = string.IsNullOrWhiteSpace(req?.RefreshToken) ? Request.Cookies[AuthCookies.Refresh] : req.RefreshToken;
        if (string.IsNullOrWhiteSpace(token)) return Unauthorized();
        return Issued(await auth.RefreshAsync(token, ct));
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout([FromBody] RefreshRequest? req, CancellationToken ct)
    {
        RequireSiteOrigin();
        var token = string.IsNullOrWhiteSpace(req?.RefreshToken) ? Request.Cookies[AuthCookies.Refresh] : req.RefreshToken;
        await auth.LogoutAsync(token, User.FindFirstValue(ClaimTypes.NameIdentifier), ct);
        AuthCookies.Clear(Response, Request.IsHttps, env.IsDevelopment());
        return Ok(new { message = "Logged out" });
    }

    ActionResult<AuthResponse> Issued(AuthResponse result)
    {
        if (!result.RequiresOtp)
        {
            var admin = result.Role is AppRoles.PlatformAdmin or AppRoles.PlatformVerifier or AppRoles.PlatformSupport;
            AuthCookies.Set(Response, result.RefreshToken, Request.IsHttps, env.IsDevelopment(), TimeSpan.FromDays(admin ? 1 : 14));
        }
        return Ok(result with { RefreshToken = "" });
    }

    void RequireSiteOrigin()
    {
        var allowed = config.GetSection("Cors:Origins").Get<string[]>() ?? ["http://localhost:5180"];
        var origin = Request.Headers.Origin.ToString();
        if (string.IsNullOrWhiteSpace(origin))
        {
            var referer = Request.Headers.Referer.ToString();
            if (string.IsNullOrWhiteSpace(referer)) return;
            if (!Uri.TryCreate(referer, UriKind.Absolute, out var uri))
                throw new SevaSetu.Application.Common.AppException("This request origin is not allowed.", 403);
            origin = uri.GetLeftPart(UriPartial.Authority);
        }
        if (!allowed.Contains(origin, StringComparer.OrdinalIgnoreCase))
            throw new SevaSetu.Application.Common.AppException("This request origin is not allowed.", 403);
    }
}
