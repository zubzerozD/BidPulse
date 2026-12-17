using BidPulse.Application.DTOs;
using BidPulse.Domain.Entities;

namespace BidPulse.Application.Common.Interfaces;

public interface IOpportunityRepository
{
    Task<bool> ExistsByExternalCodeAsync(string externalCode, CancellationToken ct = default);
    Task<HashSet<string>> GetExistingExternalCodesAsync(IEnumerable<string> codes, CancellationToken ct = default);
    Task AddAsync(Opportunity opportunity, CancellationToken ct = default);
    Task<Opportunity?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<(IReadOnlyList<Opportunity> Items, int TotalCount)> GetPagedAsync(OpportunityFilterQuery query, CancellationToken ct = default);
    Task<DashboardMetricsDto> GetMetricsAsync(CancellationToken ct = default);
    Task SaveChangesAsync(CancellationToken ct = default);
}
