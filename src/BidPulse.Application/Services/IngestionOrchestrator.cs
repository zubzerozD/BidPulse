using BidPulse.Application.Common.Interfaces;
using BidPulse.Application.DTOs;
using BidPulse.Domain.Entities;
using BidPulse.Domain.Exceptions;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace BidPulse.Application.Services;

/// <summary>
/// Orquesta la ingesta, deduplicación por ExternalCode, análisis IA con Gemini y disparo automático de Webhooks.
/// </summary>
public sealed class IngestionOrchestrator(
    ITenderSourceClient tenderSourceClient,
    IOpportunityRepository opportunityRepository,
    IMonitoringRuleRepository ruleRepository,
    IAiAnalyzerService aiAnalyzerService,
    IWebhookAlertService webhookAlertService,
    IValidator<ExternalTenderPayloadDto> payloadValidator,
    ILogger<IngestionOrchestrator> logger) : IIngestionOrchestrator
{
    public async Task<SyncResultDto> RunSyncCycleAsync(CancellationToken ct = default)
    {
        var fetchedTenders = await tenderSourceClient.FetchLatestTendersAsync(ct);
        var rule = await ruleRepository.GetActiveRuleAsync(ct);
        var keywords = rule.GetKeywords();

        var uniqueCandidates = fetchedTenders
            .Where(t => !string.IsNullOrWhiteSpace(t.ExternalCode))
            .GroupBy(t => t.ExternalCode.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .ToList();

        var existingCodes = await opportunityRepository.GetExistingExternalCodesAsync(
            uniqueCandidates.Select(t => t.ExternalCode.Trim()), ct);

        var newOpportunities = new List<OpportunitySummaryDto>();
        var analyzedCount = 0;
        var alertsTriggered = 0;
        var duplicatesSkipped = fetchedTenders.Count - uniqueCandidates.Count;

        foreach (var payload in uniqueCandidates)
        {
            var code = payload.ExternalCode.Trim();
            if (existingCodes.Contains(code))
            {
                duplicatesSkipped++;
                continue;
            }

            var validation = await payloadValidator.ValidateAsync(payload, ct);
            if (!validation.IsValid)
            {
                logger.LogWarning("Skipping invalid tender payload {ExternalCode}: {Errors}",
                    code, string.Join("; ", validation.Errors.Select(e => e.ErrorMessage)));
                continue;
            }

            var opportunity = CreateEntityFromPayload(payload);
            var alerted = await AnalyzeAndAlertAsync(opportunity, keywords, rule, ct);

            await opportunityRepository.AddAsync(opportunity, ct);
            existingCodes.Add(code);
            analyzedCount++;
            if (alerted)
            {
                alertsTriggered++;
            }

            newOpportunities.Add(opportunity.ToSummaryDto());
        }

        if (newOpportunities.Count > 0)
        {
            await opportunityRepository.SaveChangesAsync(ct);
        }

        logger.LogInformation(
            "Sync cycle completed: Fetched={Fetched}, New={New}, DuplicatesSkipped={Skipped}, Alerts={Alerts}",
            fetchedTenders.Count, newOpportunities.Count, duplicatesSkipped, alertsTriggered);

        return new SyncResultDto(
            TotalFetched: fetchedTenders.Count,
            NewIngested: newOpportunities.Count,
            DuplicatesSkipped: duplicatesSkipped,
            AnalyzedCount: analyzedCount,
            AlertsTriggered: alertsTriggered,
            ExecutedAtUtc: DateTime.UtcNow,
            NewOpportunities: newOpportunities);
    }

    public async Task<OpportunityDetailDto> IngestSingleAsync(
        ExternalTenderPayloadDto payload,
        CancellationToken ct = default)
    {
        await payloadValidator.ValidateAndThrowAsync(payload, ct);

        var code = payload.ExternalCode.Trim();
        if (await opportunityRepository.ExistsByExternalCodeAsync(code, ct))
        {
            throw new ConflictException($"La oportunidad con código externo '{code}' ya existe en el sistema.");
        }

        var rule = await ruleRepository.GetActiveRuleAsync(ct);
        var opportunity = CreateEntityFromPayload(payload);

        await AnalyzeAndAlertAsync(opportunity, rule.GetKeywords(), rule, ct);
        await opportunityRepository.AddAsync(opportunity, ct);
        await opportunityRepository.SaveChangesAsync(ct);

        return opportunity.ToDetailDto();
    }

    private async Task<bool> AnalyzeAndAlertAsync(
        Opportunity opportunity,
        IReadOnlyList<string> keywords,
        MonitoringRule rule,
        CancellationToken ct)
    {
        var analysis = await aiAnalyzerService.AnalyzeOpportunityAsync(opportunity, keywords, ct);
        opportunity.ApplyAiAnalysis(analysis);

        if (rule.IsActive && opportunity.RelevanceScore >= rule.AlertThresholdScore)
        {
            var sent = await webhookAlertService.SendHighRelevanceAlertAsync(opportunity, rule.WebhookUrl, ct);
            if (sent)
            {
                opportunity.MarkAlertSent();
                return true;
            }
        }

        return false;
    }

    private static Opportunity CreateEntityFromPayload(ExternalTenderPayloadDto payload) =>
        new(
            externalCode: payload.ExternalCode,
            title: payload.Title,
            description: payload.Description,
            organization: payload.Organization,
            estimatedAmount: payload.EstimatedAmount,
            currency: payload.Currency,
            source: payload.Source,
            externalUrl: payload.ExternalUrl,
            publishedAtUtc: payload.PublishedAtUtc ?? DateTime.UtcNow,
            closingAtUtc: payload.ClosingAtUtc);
}
