using BidPulse.Application.DTOs;
using BidPulse.Domain.Entities;

namespace BidPulse.Application.Common.Interfaces;

public interface IJwtTokenGenerator
{
    AuthResponse GenerateToken(User user);
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string passwordHash);
}
