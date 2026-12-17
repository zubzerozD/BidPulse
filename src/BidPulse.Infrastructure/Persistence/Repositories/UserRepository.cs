using BidPulse.Application.Common.Interfaces;
using BidPulse.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BidPulse.Infrastructure.Persistence.Repositories;

public sealed class UserRepository(BidPulseDbContext dbContext) : IUserRepository
{
    public Task<User?> GetByEmailAsync(string email, CancellationToken ct = default)
    {
        var normalized = email.Trim().ToLowerInvariant();
        return dbContext.Users.FirstOrDefaultAsync(u => u.Email == normalized, ct);
    }

    public Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        dbContext.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id, ct);

    public Task<bool> ExistsByEmailAsync(string email, CancellationToken ct = default)
    {
        var normalized = email.Trim().ToLowerInvariant();
        return dbContext.Users.AnyAsync(u => u.Email == normalized, ct);
    }

    public Task AddAsync(User user, CancellationToken ct = default) =>
        dbContext.Users.AddAsync(user, ct).AsTask();

    public Task SaveChangesAsync(CancellationToken ct = default) =>
        dbContext.SaveChangesAsync(ct);
}
