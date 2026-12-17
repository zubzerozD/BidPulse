using BidPulse.Application.Common.Interfaces;
using BidPulse.Application.Services;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace BidPulse.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IOpportunityService, OpportunityService>();
        services.AddScoped<IMonitoringRuleService, MonitoringRuleService>();
        services.AddScoped<IIngestionOrchestrator, IngestionOrchestrator>();

        return services;
    }
}
