using BidPulse.Application.Common.Interfaces;
using BidPulse.Application.DTOs;
using FluentValidation;

namespace BidPulse.Application.Services;

public interface IMonitoringRuleService
{
    Task<MonitoringRuleDto> GetActiveRuleAsync(CancellationToken ct = default);
    Task<MonitoringRuleDto> UpdateActiveRuleAsync(UpdateMonitoringRuleRequest request, CancellationToken ct = default);
}

public sealed class MonitoringRuleService(
    IMonitoringRuleRepository ruleRepository,
    IValidator<UpdateMonitoringRuleRequest> validator) : IMonitoringRuleService
{
    public async Task<MonitoringRuleDto> GetActiveRuleAsync(CancellationToken ct = default)
    {
        var rule = await ruleRepository.GetActiveRuleAsync(ct);
        return ToDto(rule);
    }

    public async Task<MonitoringRuleDto> UpdateActiveRuleAsync(
        UpdateMonitoringRuleRequest request,
        CancellationToken ct = default)
    {
        await validator.ValidateAndThrowAsync(request, ct);

        var rule = await ruleRepository.GetActiveRuleAsync(ct);
        rule.Update(
            request.Name,
            request.KeywordsCsv,
            request.AlertThresholdScore,
            request.WebhookUrl,
            request.IsActive);

        await ruleRepository.UpdateRuleAsync(rule, ct);
        return ToDto(rule);
    }

    private static MonitoringRuleDto ToDto(Domain.Entities.MonitoringRule rule) =>
        new(
            rule.Id,
            rule.Name,
            rule.GetKeywords(),
            rule.AlertThresholdScore,
            rule.WebhookUrl,
            rule.IsActive,
            rule.UpdatedAtUtc);
}
