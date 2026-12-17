using BidPulse.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BidPulse.Infrastructure.Persistence;

public sealed class BidPulseDbContext(DbContextOptions<BidPulseDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Opportunity> Opportunities => Set<Opportunity>();
    public DbSet<MonitoringRule> MonitoringRules => Set<MonitoringRule>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BidPulseDbContext).Assembly);
    }
}
