using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using SevaSetu.Application.Common;
using SevaSetu.Application.Dtos;

namespace SevaSetu.Application.Services;

public class LaunchCheckService(UserManager<ApplicationUser> users, IConfiguration config, IHostEnvironment env)
{
    public async Task<LaunchCheckDto> RunAsync(CancellationToken ct)
    {
        var demo = DemoLogins.Emails.ToList();
        var found = await users.Users
            .Where(u => u.Email != null && demo.Contains(u.Email))
            .Select(u => u.Email!)
            .ToListAsync(ct);
        var jwt = config["Jwt:Key"] ?? "";
        return new LaunchCheckDto(
            found.Count,
            found,
            config.GetValue("Seed:DemoUsers", false),
            string.Equals(jwt, DemoLogins.DevelopmentJwtKey, StringComparison.Ordinal),
            env.EnvironmentName);
    }
}
