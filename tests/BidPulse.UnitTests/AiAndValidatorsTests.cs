using BidPulse.Application.DTOs;
using BidPulse.Application.Validators;
using BidPulse.Domain.Entities;
using BidPulse.Domain.Enums;
using BidPulse.Infrastructure.External;
using FluentAssertions;
using Xunit;

namespace BidPulse.UnitTests;

public sealed class AiAndValidatorsTests
{
    [Fact]
    public void GeminiAiAnalyzerService_HeuristicFallback_ShouldReturnHighScoreAnd3LineSummary_WhenKeywordsMatch()
    {
        // Arrange
        var opportunity = new Opportunity(
            "4090-11-LP26",
            "Desarrollo de Plataforma Cloud en .NET 8 con Ciberseguridad e IA",
            "Arquitectura cloud con microservicios .NET, frontend React, interoperabilidad API REST y análisis con IA.",
            "Ministerio de Ciencia",
            120_000_000m,
            "CLP",
            "MercadoPublico",
            null,
            DateTime.UtcNow,
            DateTime.UtcNow.AddDays(15));

        var keywords = new[] { "cloud", ".net", "react", "ciberseguridad", "ia", "api" };

        // Act
        var result = GeminiAiAnalyzerService.AnalyzeWithHeuristic(opportunity, keywords);

        // Assert
        result.RelevanceScore.Should().BeGreaterThanOrEqualTo(75);
        result.ExecutiveSummary.Split('\n', StringSplitOptions.RemoveEmptyEntries).Should().HaveCount(3);
        result.CategoryTags.Should().Contain(["Desarrollo de Software", "Cloud & DevOps", "Ciberseguridad"]);
    }

    [Theory]
    [InlineData("Valid User", "user@bidpulse.cl", "Pass123!", true)]
    [InlineData("No", "user@bidpulse.cl", "Pass123!", false)]
    [InlineData("Valid User", "correo-invalido", "Pass123!", false)]
    [InlineData("Valid User", "user@bidpulse.cl", "123", false)]
    public void RegisterRequestValidator_ShouldValidateFieldsCorrectly(
        string fullName,
        string email,
        string password,
        bool expectedValid)
    {
        var validator = new RegisterRequestValidator();
        var result = validator.Validate(new RegisterRequest(fullName, email, password, UserRole.Analyst));

        result.IsValid.Should().Be(expectedValid);
    }

    [Theory]
    [InlineData("EXT-001", "Título válido de licitación TI", "Descripción suficientemente larga para pasar la validación.", "SII", true)]
    [InlineData("", "Título válido de licitación TI", "Descripción suficientemente larga.", "SII", false)]
    [InlineData("EXT-001", "ABC", "Descripción suficientemente larga.", "SII", false)]
    [InlineData("EXT-001", "Título válido", "Corta", "SII", false)]
    public void ExternalTenderPayloadValidator_ShouldValidatePayloadsCorrectly(
        string code,
        string title,
        string description,
        string organization,
        bool expectedValid)
    {
        var validator = new ExternalTenderPayloadValidator();
        var result = validator.Validate(new ExternalTenderPayloadDto(code, title, description, organization));

        result.IsValid.Should().Be(expectedValid);
    }
}
