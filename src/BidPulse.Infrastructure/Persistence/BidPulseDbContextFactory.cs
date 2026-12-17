using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace BidPulse.Infrastructure.Persistence;

/// <summary>
/// Permite generar migraciones Code-First de EF Core para PostgreSQL sin requerir conexión activa en tiempo de diseño.
/// </summary>
public sealed class BidPulseDbContextFactory : IDesignTimeDbContextFactory<BidPulseDbContext>
{
    public BidPulseDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<BidPulseDbContext>();
        optionsBuilder.UseNpgsql("Host=localhost;Port=5432;Database=bidpulse;Username=postgres;Password=postgres");
        return new BidPulseDbContext(optionsBuilder.Options);
    }
}
