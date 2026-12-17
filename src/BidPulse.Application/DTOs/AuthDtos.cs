using BidPulse.Domain.Enums;

namespace BidPulse.Application.DTOs;

public sealed record RegisterRequest(
    string FullName,
    string Email,
    string Password,
    UserRole Role = UserRole.Analyst);

public sealed record LoginRequest(
    string Email,
    string Password);

public sealed record UserProfileDto(
    Guid Id,
    string FullName,
    string Email,
    string Role,
    DateTime CreatedAtUtc);

public sealed record AuthResponse(
    string AccessToken,
    DateTime ExpiresAtUtc,
    UserProfileDto User);
