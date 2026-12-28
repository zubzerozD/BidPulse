using System.Text.Json;
using BidPulse.Application.Common.Interfaces;
using BidPulse.Application.DTOs;
using BidPulse.Application.Services;
using BidPulse.Application.Validators;
using BidPulse.Domain.Entities;
using BidPulse.Domain.Enums;
using BidPulse.Domain.Exceptions;
using BidPulse.Infrastructure.Options;
using BidPulse.Infrastructure.Security;
using FluentAssertions;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace BidPulse.UnitTests;

public sealed class AuthServiceTests
{
    private readonly Mock<IUserRepository> _userRepoMock = new();
    private readonly PasswordHasher _passwordHasher = new();
    private readonly JwtTokenGenerator _jwtGenerator = new(Microsoft.Extensions.Options.Options.Create(new JwtOptions
    {
        SecretKey = "Unit_Test_Secret_Key_With_At_Least_32_Characters!",
        Issuer = "BidPulse.Test",
        Audience = "BidPulse.TestClient",
        ExpirationMinutes = 60
    }));

    private AuthService CreateSut() =>
        new(
            _userRepoMock.Object,
            _passwordHasher,
            _jwtGenerator,
            new RegisterRequestValidator(),
            new LoginRequestValidator());

    [Fact]
    public async Task AuthService_Register_ShouldThrowConflictException_WhenEmailAlreadyExists()
    {
        // Arrange
        _userRepoMock.Setup(r => r.ExistsByEmailAsync("admin@bidpulse.cl", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var sut = CreateSut();
        var request = new RegisterRequest("Carlos Admin", "admin@bidpulse.cl", "Secret123!");

        // Act
        Func<Task> act = () => sut.RegisterAsync(request);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
        _userRepoMock.Verify(r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AuthService_Register_ShouldAssignAnalystRole_WhenPayloadRequestsAdmin()
    {
        // Arrange
        const string json = """
            {"fullName":"Usuario Externo","email":"externo@bidpulse.cl","password":"Secret123!","role":"Admin"}
            """;
        var request = JsonSerializer.Deserialize<RegisterRequest>(
            json, new JsonSerializerOptions(JsonSerializerDefaults.Web))!;

        User? savedUser = null;
        _userRepoMock.Setup(r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Callback<User, CancellationToken>((user, _) => savedUser = user);

        var sut = CreateSut();

        // Act
        var response = await sut.RegisterAsync(request);

        // Assert
        savedUser!.Role.Should().Be(UserRole.Analyst);
        response.User.Role.Should().Be("Analyst");
    }

    [Fact]
    public async Task AuthService_Login_ShouldReturnJwtToken_WhenCredentialsAreValid()
    {
        // Arrange
        var hash = _passwordHasher.Hash("Analista123!");
        var existingUser = new User("Valentina Analista", "analista@bidpulse.cl", hash, UserRole.Analyst);

        _userRepoMock.Setup(r => r.GetByEmailAsync("analista@bidpulse.cl", It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingUser);

        var sut = CreateSut();

        // Act
        var response = await sut.LoginAsync(new LoginRequest("analista@bidpulse.cl", "Analista123!"));

        // Assert
        response.AccessToken.Should().NotBeNullOrWhiteSpace();
        response.User.Email.Should().Be("analista@bidpulse.cl");
        response.User.Role.Should().Be("Analyst");
        response.ExpiresAtUtc.Should().BeAfter(DateTime.UtcNow);
    }
}
