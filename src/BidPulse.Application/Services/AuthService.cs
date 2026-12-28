using BidPulse.Application.Common.Interfaces;
using BidPulse.Application.DTOs;
using BidPulse.Domain.Entities;
using BidPulse.Domain.Enums;
using BidPulse.Domain.Exceptions;
using FluentValidation;

namespace BidPulse.Application.Services;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default);
    Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default);
    Task<UserProfileDto> GetProfileAsync(Guid userId, CancellationToken ct = default);
}

public sealed class AuthService(
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    IJwtTokenGenerator jwtTokenGenerator,
    IValidator<RegisterRequest> registerValidator,
    IValidator<LoginRequest> loginValidator) : IAuthService
{
    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        await registerValidator.ValidateAndThrowAsync(request, ct);

        if (await userRepository.ExistsByEmailAsync(request.Email, ct))
        {
            throw new ConflictException($"Ya existe una cuenta registrada con el correo '{request.Email}'.");
        }

        var passwordHash = passwordHasher.Hash(request.Password);
        // El registro es público: el rol nunca lo decide quien se registra.
        var user = new User(request.FullName, request.Email, passwordHash, UserRole.Analyst);

        await userRepository.AddAsync(user, ct);
        await userRepository.SaveChangesAsync(ct);

        return jwtTokenGenerator.GenerateToken(user);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        await loginValidator.ValidateAndThrowAsync(request, ct);

        var user = await userRepository.GetByEmailAsync(request.Email, ct);
        if (user is null || !passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            throw new UnauthorizedAccessException("Credenciales inválidas. Verifica tu correo y contraseña.");
        }

        return jwtTokenGenerator.GenerateToken(user);
    }

    public async Task<UserProfileDto> GetProfileAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await userRepository.GetByIdAsync(userId, ct)
            ?? throw new NotFoundException($"Usuario '{userId}' no encontrado.");

        return new UserProfileDto(user.Id, user.FullName, user.Email, user.Role.ToString(), user.CreatedAtUtc);
    }
}
