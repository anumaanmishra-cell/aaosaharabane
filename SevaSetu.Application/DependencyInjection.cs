using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using SevaSetu.Application.Services;

namespace SevaSetu.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssemblyContaining<AuthService>();
        services.AddScoped<AuthService>();
        services.AddScoped<LookupService>();
        services.AddScoped<CareAccess>();
        services.AddScoped<KycService>();
        services.AddScoped<VisitService>();
        services.AddScoped<BillingService>();
        services.AddSingleton<IIdentityCheck, OfflineXmlIdentityCheck>();
        services.AddScoped<CareOrgService>();
        services.AddScoped<LaunchCheckService>();
        return services;
    }
}
