using BidPulse.Application.DTOs;
using BidPulse.Domain.Entities;
using BidPulse.Domain.ValueObjects;

namespace BidPulse.Application.Common.Interfaces;

public interface ITenderSourceClient
{
    Task<IReadOnlyList<ExternalTenderPayloadDto>> FetchLatestTendersAsync(CancellationToken ct = default);
}

public interface IAiAnalyzerService
{
    Task<AiAnalysisResult> AnalyzeOpportunityAsync(
        Opportunity opportunity,
        IReadOnlyList<string> targetKeywords,
        CancellationToken ct = default);
}

public interface IWebhookAlertService
{
    Task<bool> SendHighRelevanceAlertAsync(
        Opportunity opportunity,
        string? customWebhookUrl,
        CancellationToken ct = default);
}

public interface IIngestionOrchestrator
{
    Task<SyncResultDto> RunSyncCycleAsync(CancellationToken ct = default);
    Task<OpportunityDetailDto> IngestSingleAsync(ExternalTenderPayloadDto payload, CancellationToken ct = default);
}
