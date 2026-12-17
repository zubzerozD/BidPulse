using BidPulse.Domain.Entities;

namespace BidPulse.Application.Common.Interfaces;

public interface IMonitoringRuleRepository
{
    Task<MonitoringRule> GetActiveRuleAsync(CancellationToken ct = default);
    Task UpdateRuleAsync(MonitoringRule rule, CancellationToken ct = default);
}
