namespace BidPulse.Application.DTOs;

public sealed record SyncResultDto(
    int TotalFetched,
    int NewIngested,
    int DuplicatesSkipped,
    int AnalyzedCount,
    int AlertsTriggered,
    DateTime ExecutedAtUtc,
    IReadOnlyList<OpportunitySummaryDto> NewOpportunities);

public sealed record MonitoringRuleDto(
    Guid Id,
    string Name,
    IReadOnlyList<string> Keywords,
    int AlertThresholdScore,
    string? WebhookUrl,
    bool IsActive,
    DateTime UpdatedAtUtc);

public sealed record UpdateMonitoringRuleRequest(
    string Name,
    string KeywordsCsv,
    int AlertThresholdScore,
    string? WebhookUrl,
    bool IsActive);
