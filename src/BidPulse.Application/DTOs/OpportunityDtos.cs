using BidPulse.Domain.Entities;
using BidPulse.Domain.Enums;

namespace BidPulse.Application.DTOs;

public sealed record OpportunityFilterQuery(
    int? MinScore = null,
    OpportunityStatus? Status = null,
    string? Search = null,
    int Page = 1,
    int PageSize = 12);

public sealed record OpportunitySummaryDto(
    Guid Id,
    string ExternalCode,
    string Title,
    string Organization,
    decimal? EstimatedAmount,
    string Currency,
    string Source,
    DateTime PublishedAtUtc,
    DateTime? ClosingAtUtc,
    string Status,
    int? RelevanceScore,
    string? ExecutiveSummary,
    IReadOnlyList<string> CategoryTags,
    bool AlertDispatched);

public sealed record OpportunityDetailDto(
    Guid Id,
    string ExternalCode,
    string Title,
    string Description,
    string Organization,
    decimal? EstimatedAmount,
    string Currency,
    string Source,
    string? ExternalUrl,
    DateTime PublishedAtUtc,
    DateTime? ClosingAtUtc,
    string Status,
    int? RelevanceScore,
    string? ExecutiveSummary,
    IReadOnlyList<string> CategoryTags,
    bool AlertDispatched,
    DateTime? AlertDispatchedAtUtc,
    DateTime CreatedAtUtc,
    DateTime? AnalyzedAtUtc);

public sealed record UpdateStatusRequest(OpportunityStatus Status);

public sealed record ExternalTenderPayloadDto(
    string ExternalCode,
    string Title,
    string Description,
    string Organization,
    decimal? EstimatedAmount = null,
    string Currency = "CLP",
    string Source = "WebhookScraper",
    string? ExternalUrl = null,
    DateTime? PublishedAtUtc = null,
    DateTime? ClosingAtUtc = null);

public sealed record DashboardMetricsDto(
    int TotalOpportunities,
    int HighRelevanceCount,
    int AlertsSentCount,
    double AverageScore,
    int NewCount,
    int AnalyzedCount,
    int DiscardedCount);

public static class OpportunityMappings
{
    public static OpportunitySummaryDto ToSummaryDto(this Opportunity entity) =>
        new(
            entity.Id,
            entity.ExternalCode,
            entity.Title,
            entity.Organization,
            entity.EstimatedAmount,
            entity.Currency,
            entity.Source,
            entity.PublishedAtUtc,
            entity.ClosingAtUtc,
            entity.Status.ToString(),
            entity.RelevanceScore,
            entity.ExecutiveSummary,
            entity.GetCategoryTags(),
            entity.AlertDispatched);

    public static OpportunityDetailDto ToDetailDto(this Opportunity entity) =>
        new(
            entity.Id,
            entity.ExternalCode,
            entity.Title,
            entity.Description,
            entity.Organization,
            entity.EstimatedAmount,
            entity.Currency,
            entity.Source,
            entity.ExternalUrl,
            entity.PublishedAtUtc,
            entity.ClosingAtUtc,
            entity.Status.ToString(),
            entity.RelevanceScore,
            entity.ExecutiveSummary,
            entity.GetCategoryTags(),
            entity.AlertDispatched,
            entity.AlertDispatchedAtUtc,
            entity.CreatedAtUtc,
            entity.AnalyzedAtUtc);
}
