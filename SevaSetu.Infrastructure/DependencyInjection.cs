using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SevaSetu.Application;
using SevaSetu.Application.Common;
using SevaSetu.Infrastructure.Persistence;
using SevaSetu.Infrastructure.Security;
using SevaSetu.Infrastructure.Storage;
using SevaSetu.Infrastructure.Workers;

namespace SevaSetu.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.AddDbContext<AppDbContext>(o =>
        {
            o.UseSqlServer(config.GetConnectionString("DefaultConnection"), sql =>
                sql.EnableRetryOnFailure(10, TimeSpan.FromSeconds(30), null));
            o.ConfigureWarnings(w => w.Ignore(RelationalEventId.PendingModelChangesWarning));
        });
        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IKycStore>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IVisitStore>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IBillingStore>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddIdentityCore<ApplicationUser>(o =>
            {
                o.Password.RequiredLength = 8;
                o.Password.RequireDigit = true;
                o.Password.RequireLowercase = true;
                o.Password.RequireUppercase = true;
                o.Password.RequireNonAlphanumeric = false;
                o.Lockout.AllowedForNewUsers = true;
                o.Lockout.MaxFailedAccessAttempts = 6;
                o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                o.User.RequireUniqueEmail = true;
            })
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders();
        services.Configure<DataProtectionTokenProviderOptions>(o => o.TokenLifespan = TimeSpan.FromHours(1));
        services.AddApplication();
        services.AddHttpClient();
        services.AddSingleton<IFileScanner, FileScanner>();
        services.AddSingleton<IPhotoStore, PhotoStore>();
        services.AddScoped<IOtpNotifier, OtpNotifier>();
        services.AddHostedService<VisitReminderWorker>();
        return services;
    }
}
