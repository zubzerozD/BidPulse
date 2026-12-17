using BidPulse.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BidPulse.Infrastructure.Persistence.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");
        builder.HasKey(u => u.Id);

        builder.Property(u => u.FullName).HasMaxLength(100).IsRequired();
        builder.Property(u => u.Email).HasMaxLength(150).IsRequired();
        builder.HasIndex(u => u.Email).IsUnique();
        builder.Property(u => u.PasswordHash).HasMaxLength(200).IsRequired();
        builder.Property(u => u.Role).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(u => u.CreatedAtUtc).IsRequired();
    }
}

public sealed class OpportunityConfiguration : IEntityTypeConfiguration<Opportunity>
{
    public void Configure(EntityTypeBuilder<Opportunity> builder)
    {
        builder.ToTable("opportunities");
        builder.HasKey(o => o.Id);

        builder.Property(o => o.ExternalCode).HasMaxLength(64).IsRequired();
        builder.HasIndex(o => o.ExternalCode).IsUnique();

        builder.Property(o => o.Title).HasMaxLength(300).IsRequired();
        builder.Property(o => o.Description).HasMaxLength(4000).IsRequired();
        builder.Property(o => o.Organization).HasMaxLength(200).IsRequired();
        builder.Property(o => o.EstimatedAmount).HasPrecision(18, 2);
        builder.Property(o => o.Currency).HasMaxLength(10).IsRequired();
        builder.Property(o => o.Source).HasMaxLength(50).IsRequired();
        builder.Property(o => o.ExternalUrl).HasMaxLength(500);

        builder.Property(o => o.Status).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.HasIndex(o => o.Status);
        builder.HasIndex(o => o.RelevanceScore);

        builder.Property(o => o.ExecutiveSummary).HasMaxLength(1500);
        builder.Property(o => o.CategoryTagsCsv).HasMaxLength(400);
    }
}

public sealed class MonitoringRuleConfiguration : IEntityTypeConfiguration<MonitoringRule>
{
    public void Configure(EntityTypeBuilder<MonitoringRule> builder)
    {
        builder.ToTable("monitoring_rules");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.Name).HasMaxLength(120).IsRequired();
        builder.Property(r => r.KeywordsCsv).HasMaxLength(1000).IsRequired();
        builder.Property(r => r.AlertThresholdScore).IsRequired();
        builder.Property(r => r.WebhookUrl).HasMaxLength(500);
    }
}
