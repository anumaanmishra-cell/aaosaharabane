using System.Net;
using System.Net.Http.Json;
using System.Net.Mail;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SevaSetu.Application.Common;
using SevaSetu.Domain;

namespace SevaSetu.Infrastructure.Security;

public class OtpNotifier(IConfiguration config, IHttpClientFactory http, ILogger<OtpNotifier> logger) : IOtpNotifier
{
    public bool IsConfigured =>
        (!string.IsNullOrWhiteSpace(config["WhatsApp:AccessToken"]) && !string.IsNullOrWhiteSpace(config["WhatsApp:PhoneNumberId"]))
        || (!string.IsNullOrWhiteSpace(config["Smtp:Host"]) && !string.IsNullOrWhiteSpace(config["Smtp:From"]));

    public Task SendLoginCodeAsync(ApplicationUser user, string code, CancellationToken ct) =>
        DeliverAsync(user, $"AaoSaharaBane login code: {code}. It expires in 10 minutes.", ct);

    public Task SendPasswordResetAsync(ApplicationUser user, string resetToken, CancellationToken ct)
    {
        var site = (config["App:PublicUrl"] ?? "http://localhost:5180").TrimEnd('/');
        var identifier = Uri.EscapeDataString(user.Email ?? user.PhoneNumber ?? "");
        var token = Uri.EscapeDataString(resetToken);
        var link = $"{site}/reset-password?identifier={identifier}&token={token}";
        return DeliverAsync(user, $"AaoSaharaBane password reset: {link} This link expires in 1 hour.", ct);
    }

    async Task DeliverAsync(ApplicationUser user, string body, CancellationToken ct)
    {
        var sent = await TryWhatsAppAsync(user, body, ct) || await TryEmailAsync(user, body, ct);
        if (!sent)
            logger.LogWarning("Account message was not delivered for user {UserId}. Configure WhatsApp or Smtp.", user.Id);
    }

    async Task<bool> TryWhatsAppAsync(ApplicationUser user, string body, CancellationToken ct)
    {
        var token = config["WhatsApp:AccessToken"];
        var phoneId = config["WhatsApp:PhoneNumberId"];
        var phone = user.PhoneNumber;
        if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(phoneId) || string.IsNullOrWhiteSpace(phone))
            return false;
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Post, $"https://graph.facebook.com/v21.0/{phoneId}/messages");
            req.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);
            req.Content = JsonContent.Create(new
            {
                messaging_product = "whatsapp",
                to = phone,
                type = "text",
                text = new { body }
            });
            var res = await http.CreateClient().SendAsync(req, ct);
            return res.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "WhatsApp delivery failed for user {UserId}.", user.Id);
            return false;
        }
    }

    async Task<bool> TryEmailAsync(ApplicationUser user, string body, CancellationToken ct)
    {
        var host = config["Smtp:Host"];
        var from = config["Smtp:From"];
        var email = user.Email;
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(from) || string.IsNullOrWhiteSpace(email) || email.EndsWith("@sevasetu.local", StringComparison.OrdinalIgnoreCase))
            return false;
        try
        {
            using var client = new SmtpClient(host, int.TryParse(config["Smtp:Port"], out var port) ? port : 587)
            {
                EnableSsl = !string.Equals(config["Smtp:Ssl"], "false", StringComparison.OrdinalIgnoreCase),
                Credentials = string.IsNullOrWhiteSpace(config["Smtp:User"])
                    ? CredentialCache.DefaultNetworkCredentials
                    : new NetworkCredential(config["Smtp:User"], config["Smtp:Password"])
            };
            using var message = new MailMessage(from, email, "AaoSaharaBane account code", body);
            await client.SendMailAsync(message, ct);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Email delivery failed for user {UserId}.", user.Id);
            return false;
        }
    }
}
