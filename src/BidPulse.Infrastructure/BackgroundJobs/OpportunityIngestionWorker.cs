using BidPulse.Application.Common.Interfaces;
using BidPulse.Infrastructure.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BidPulse.Infrastructure.BackgroundJobs;

/// <summary>
/// Worker nativo de .NET 8 que ejecuta periódicamente el ciclo de ingesta, deduplicación, scoring IA y alertas.
/// </summary>
public sealed class OpportunityIngestionWorker(
    IServiceScopeFactory scopeFactory,
    IOptions<IngestionOptions> options,
    ILogger<OpportunityIngestionWorker> logger) : BackgroundService
{
    private readonly IngestionOptions _options = options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromMinutes(Math.Max(1, _options.IntervalMinutes));
        logger.LogInformation("OpportunityIngestionWorker initialized. Interval: {Minutes} min.", interval.TotalMinutes);

        if (_options.RunOnStartup)
        {
            await ExecuteCycleSafelyAsync(stoppingToken);
        }

        using var timer = new PeriodicTimer(interval);
        while (!stoppingToken.IsCancellationRequested && await timer.WaitForNextTickAsync(stoppingToken))
        {
            await ExecuteCycleSafelyAsync(stoppingToken);
        }
    }

    private async Task ExecuteCycleSafelyAsync(CancellationToken ct)
    {
        try
        {
            using var scope = scopeFactory.CreateScope();
            var orchestrator = scope.ServiceProvider.GetRequiredService<IIngestionOrchestrator>();
            var result = await orchestrator.RunSyncCycleAsync(ct);

            logger.LogInformation(
                "Scheduled ingestion finished: New={New}, DuplicatesSkipped={Skipped}, Alerts={Alerts}",
                result.NewIngested, result.DuplicatesSkipped, result.AlertsTriggered);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // Apagado limpio del host
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled error in OpportunityIngestionWorker cycle.");
        }
    }
}
