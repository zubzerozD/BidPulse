using BidPulse.Application.Common.Interfaces;
using BidPulse.Application.Common.Models;
using BidPulse.Application.DTOs;
using BidPulse.Domain.Exceptions;
using FluentValidation;

namespace BidPulse.Application.Services;

public interface IOpportunityService
{
    Task<PagedResult<OpportunitySummaryDto>> GetOpportunitiesAsync(OpportunityFilterQuery query, CancellationToken ct = default);
    Task<OpportunityDetailDto> GetOpportunityByIdAsync(Guid id, CancellationToken ct = default);
    Task<OpportunityDetailDto> UpdateStatusAsync(Guid id, UpdateStatusRequest request, CancellationToken ct = default);
    Task<DashboardMetricsDto> GetMetricsAsync(CancellationToken ct = default);
}

public sealed class OpportunityService(
    IOpportunityRepository opportunityRepository,
    IValidator<UpdateStatusRequest> updateStatusValidator) : IOpportunityService
{
    public async Task<PagedResult<OpportunitySummaryDto>> GetOpportunitiesAsync(
        OpportunityFilterQuery query,
        CancellationToken ct = default)
    {
        var page = query.Page < 1 ? 1 : query.Page;
        var pageSize = query.PageSize is < 1 or > 100 ? 12 : query.PageSize;
        var normalizedQuery = query with { Page = page, PageSize = pageSize };

        var (items, totalCount) = await opportunityRepository.GetPagedAsync(normalizedQuery, ct);
        var dtos = items.Select(o => o.ToSummaryDto()).ToList();

        return new PagedResult<OpportunitySummaryDto>(dtos, totalCount, page, pageSize);
    }

    public async Task<OpportunityDetailDto> GetOpportunityByIdAsync(Guid id, CancellationToken ct = default)
    {
        var opportunity = await opportunityRepository.GetByIdAsync(id, ct)
            ?? throw new NotFoundException($"Oportunidad con ID '{id}' no encontrada.");

        return opportunity.ToDetailDto();
    }

    public async Task<OpportunityDetailDto> UpdateStatusAsync(
        Guid id,
        UpdateStatusRequest request,
        CancellationToken ct = default)
    {
        await updateStatusValidator.ValidateAndThrowAsync(request, ct);

        var opportunity = await opportunityRepository.GetByIdAsync(id, ct)
            ?? throw new NotFoundException($"Oportunidad con ID '{id}' no encontrada.");

        opportunity.ChangeStatus(request.Status);
        await opportunityRepository.SaveChangesAsync(ct);

        return opportunity.ToDetailDto();
    }

    public Task<DashboardMetricsDto> GetMetricsAsync(CancellationToken ct = default) =>
        opportunityRepository.GetMetricsAsync(ct);
}
