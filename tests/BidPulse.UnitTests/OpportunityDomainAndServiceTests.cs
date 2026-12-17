using BidPulse.Application.Common.Interfaces;
using BidPulse.Application.DTOs;
using BidPulse.Application.Services;
using BidPulse.Application.Validators;
using BidPulse.Domain.Entities;
using BidPulse.Domain.Enums;
using BidPulse.Domain.Exceptions;
using BidPulse.Domain.ValueObjects;
using FluentAssertions;
using Moq;
using Xunit;

namespace BidPulse.UnitTests;

public sealed class OpportunityDomainAndServiceTests
{
    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void Opportunity_ApplyAiAnalysis_ShouldThrowDomainException_WhenScoreIsOutOfRange(int invalidScore)
    {
        // Arrange
        var opportunity = new Opportunity(
            "TEST-100",
            "Desarrollo de Software Empresarial",
            "Descripción técnica de plataforma B2B.",
            "Empresa Pública",
            10_000_000m,
            "CLP",
            "MercadoPublico",
            null,
            DateTime.UtcNow,
            null);

        var invalidResult = new AiAnalysisResult("Resumen 1\nResumen 2\nResumen 3", invalidScore, ["Software"]);

        // Act
        Action act = () => opportunity.ApplyAiAnalysis(invalidResult);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("*between 0 and 100*");
    }

    [Fact]
    public async Task OpportunityService_UpdateStatus_ShouldChangeStatus_WhenOpportunityExists()
    {
        // Arrange
        var repoMock = new Mock<IOpportunityRepository>();
        var opportunity = new Opportunity(
            "TEST-200",
            "Plataforma Analítica de Datos",
            "Proyecto de datos y cloud en AWS.",
            "SII Chile",
            55_000_000m,
            "CLP",
            "MercadoPublico",
            null,
            DateTime.UtcNow,
            null);

        repoMock.Setup(r => r.GetByIdAsync(opportunity.Id, It.IsAny<CancellationToken>()))
            .ReturnsAsync(opportunity);

        var service = new OpportunityService(repoMock.Object, new UpdateStatusRequestValidator());

        // Act
        var updated = await service.UpdateStatusAsync(opportunity.Id, new UpdateStatusRequest(OpportunityStatus.Discarded));

        // Assert
        updated.Status.Should().Be(OpportunityStatus.Discarded.ToString());
        opportunity.Status.Should().Be(OpportunityStatus.Discarded);
        repoMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task OpportunityService_GetById_ShouldThrowNotFoundException_WhenIdDoesNotExist()
    {
        // Arrange
        var repoMock = new Mock<IOpportunityRepository>();
        var missingId = Guid.NewGuid();
        repoMock.Setup(r => r.GetByIdAsync(missingId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Opportunity?)null);

        var service = new OpportunityService(repoMock.Object, new UpdateStatusRequestValidator());

        // Act
        Func<Task> act = () => service.GetOpportunityByIdAsync(missingId);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }
}
