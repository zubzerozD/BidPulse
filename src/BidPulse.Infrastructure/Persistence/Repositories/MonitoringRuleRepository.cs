using BidPulse.Application.Common.Interfaces;
using BidPulse.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BidPulse.Infrastructure.Persistence.Repositories;

public sealed class MonitoringRuleRepository(BidPulseDbContext dbContext) : IMonitoringRuleRepository
{
    private const string DefaultKeywords =
        "software,cloud,ciberseguridad,desarrollo,.net,react,ia,datos,interoperabilidad,api,licencias,devops";

    public async Task<MonitoringRule> GetActiveRuleAsync(CancellationToken ct = default)
    {
        var rule = await dbContext.MonitoringRules
            .OrderByDescending(r => r.IsActive)
            .FirstOrDefaultAsync(ct);

        if (rule is not null)
        {
            return rule;
        }

        rule = new MonitoringRule("Regla Principal TI & Cloud B2B", DefaultKeywords, 75);
        await dbContext.MonitoringRules.AddAsync(rule, ct);
        await dbContext.SaveChangesAsync(ct);
        return rule;
    }

    public async Task UpdateRuleAsync(MonitoringRule rule, CancellationToken ct = default)
    {
        dbContext.MonitoringRules.Update(rule);
        await dbContext.SaveChangesAsync(ct);
    }
}
