using BidPulse.Application.Common.Interfaces;
using BidPulse.Application.DTOs;
using BidPulse.Domain.Entities;
using BidPulse.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace BidPulse.Infrastructure.Persistence.Repositories;

public sealed class OpportunityRepository(BidPulseDbContext dbContext) : IOpportunityRepository
{
    public Task<bool> ExistsByExternalCodeAsync(string externalCode, CancellationToken ct = default)
    {
        var normalized = externalCode.Trim();
        return dbContext.Opportunities.AnyAsync(o => o.ExternalCode == normalized, ct);
    }

    public async Task<HashSet<string>> GetExistingExternalCodesAsync(
        IEnumerable<string> codes,
        CancellationToken ct = default)
    {
        var codeList = codes.Select(c => c.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (codeList.Count == 0)
        {
            return new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        }

        var existing = await dbContext.Opportunities
            .Where(o => codeList.Contains(o.ExternalCode))
            .Select(o => o.ExternalCode)
            .ToListAsync(ct);

        return new HashSet<string>(existing, StringComparer.OrdinalIgnoreCase);
    }

    public Task AddAsync(Opportunity opportunity, CancellationToken ct = default) =>
        dbContext.Opportunities.AddAsync(opportunity, ct).AsTask();

    public Task<Opportunity?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        dbContext.Opportunities.FirstOrDefaultAsync(o => o.Id == id, ct);

    public async Task<(IReadOnlyList<Opportunity> Items, int TotalCount)> GetPagedAsync(
        OpportunityFilterQuery query,
        CancellationToken ct = default)
    {
        var baseQuery = dbContext.Opportunities.AsNoTracking().AsQueryable();

        if (query.MinScore.HasValue)
        {
            baseQuery = baseQuery.Where(o => o.RelevanceScore >= query.MinScore.Value);
        }

        if (query.Status.HasValue)
        {
            baseQuery = baseQuery.Where(o => o.Status == query.Status.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLowerInvariant();
            baseQuery = baseQuery.Where(o =>
                o.ExternalCode.ToLower().Contains(term) ||
                o.Title.ToLower().Contains(term) ||
                o.Organization.ToLower().Contains(term) ||
                o.Description.ToLower().Contains(term) ||
                o.CategoryTagsCsv.ToLower().Contains(term));
        }

        var totalCount = await baseQuery.CountAsync(ct);

        var items = await baseQuery
            .OrderByDescending(o => o.RelevanceScore ?? -1)
            .ThenByDescending(o => o.PublishedAtUtc)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(ct);

        return (items, totalCount);
    }

    public async Task<DashboardMetricsDto> GetMetricsAsync(CancellationToken ct = default)
    {
        var records = await dbContext.Opportunities
            .AsNoTracking()
            .Select(o => new { o.Status, o.RelevanceScore, o.AlertDispatched })
            .ToListAsync(ct);

        var total = records.Count;
        var scored = records.Where(r => r.RelevanceScore.HasValue).Select(r => r.RelevanceScore!.Value).ToList();
        var avgScore = scored.Count > 0 ? Math.Round(scored.Average(), 1) : 0.0;

        return new DashboardMetricsDto(
            TotalOpportunities: total,
            HighRelevanceCount: records.Count(r => r.RelevanceScore >= 75),
            AlertsSentCount: records.Count(r => r.AlertDispatched || r.Status == OpportunityStatus.AlertSent),
            AverageScore: avgScore,
            NewCount: records.Count(r => r.Status == OpportunityStatus.New),
            AnalyzedCount: records.Count(r => r.Status == OpportunityStatus.Analyzed),
            DiscardedCount: records.Count(r => r.Status == OpportunityStatus.Discarded));
    }

    public Task SaveChangesAsync(CancellationToken ct = default) =>
        dbContext.SaveChangesAsync(ct);
}
