using BidPulse.Application.Common.Interfaces;
using BidPulse.Application.DTOs;
using BidPulse.Application.Services;
using BidPulse.Application.Validators;
using BidPulse.Domain.Entities;
using BidPulse.Domain.Enums;
using BidPulse.Domain.ValueObjects;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace BidPulse.UnitTests;

public sealed class IngestionOrchestratorTests
{
    private readonly Mock<ITenderSourceClient> _tenderSourceMock = new();
    private readonly Mock<IOpportunityRepository> _opportunityRepoMock = new();
    private readonly Mock<IMonitoringRuleRepository> _ruleRepoMock = new();
    private readonly Mock<IAiAnalyzerService> _aiAnalyzerMock = new();
    private readonly Mock<IWebhookAlertService> _webhookMock = new();

    private IngestionOrchestrator CreateSut() =>
        new(
            _tenderSourceMock.Object,
            _opportunityRepoMock.Object,
            _ruleRepoMock.Object,
            _aiAnalyzerMock.Object,
            _webhookMock.Object,
            new ExternalTenderPayloadValidator(),
            NullLogger<IngestionOrchestrator>.Instance);

    [Fact]
    public async Task IngestionOrchestrator_ShouldSkipDuplicateExternalCodes_AndOnlyProcessNewTenders()
    {
        // Arrange
        var rule = new MonitoringRule("Default", "software,cloud,.net", 75);
        _ruleRepoMock.Setup(r => r.GetActiveRuleAsync(It.IsAny<CancellationToken>())).ReturnsAsync(rule);

        var fetched = new List<ExternalTenderPayloadDto>
        {
            new("EXISTING-001", "Licitación Duplicada DB", "Descripción de prueba existente", "Organismo A"),
            new("NEW-002", "Plataforma Cloud .NET 8", "Desarrollo de software cloud con microservicios .NET", "Organismo B"),
            new("NEW-002", "Plataforma Cloud .NET 8 (Repetida en Lote)", "Duplicado dentro del mismo payload", "Organismo B")
        };

        _tenderSourceMock.Setup(c => c.FetchLatestTendersAsync(It.IsAny<CancellationToken>())).ReturnsAsync(fetched);
        _opportunityRepoMock
            .Setup(r => r.GetExistingExternalCodesAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HashSet<string>(["EXISTING-001"], StringComparer.OrdinalIgnoreCase));

        _aiAnalyzerMock
            .Setup(a => a.AnalyzeOpportunityAsync(It.IsAny<Opportunity>(), It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AiAnalysisResult("Línea 1\nLínea 2\nLínea 3", 65, ["Cloud"]));

        var sut = CreateSut();

        // Act
        var result = await sut.RunSyncCycleAsync();

        // Assert
        result.TotalFetched.Should().Be(3);
        result.NewIngested.Should().Be(1);
        result.DuplicatesSkipped.Should().Be(2);
        result.AnalyzedCount.Should().Be(1);
        result.NewOpportunities.Should().ContainSingle(o => o.ExternalCode == "NEW-002");

        _opportunityRepoMock.Verify(r => r.AddAsync(It.Is<Opportunity>(o => o.ExternalCode == "NEW-002"), It.IsAny<CancellationToken>()), Times.Once);
        _opportunityRepoMock.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _aiAnalyzerMock.Verify(a => a.AnalyzeOpportunityAsync(It.IsAny<Opportunity>(), It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task IngestionOrchestrator_ShouldTriggerWebhookAlert_WhenRelevanceScoreIsAtOrAbove75()
    {
        // Arrange
        var rule = new MonitoringRule("TI High", "software,cloud,ciberseguridad", 75, "https://hooks.example.com/alert");
        _ruleRepoMock.Setup(r => r.GetActiveRuleAsync(It.IsAny<CancellationToken>())).ReturnsAsync(rule);

        var payload = new ExternalTenderPayloadDto(
            "HIGH-085",
            "Sistema Cloud de Ciberseguridad B2B",
            "Implementación integral de software cloud con ciberseguridad avanzada.",
            "Ministerio TI");

        _tenderSourceMock.Setup(c => c.FetchLatestTendersAsync(It.IsAny<CancellationToken>())).ReturnsAsync([payload]);
        _opportunityRepoMock
            .Setup(r => r.GetExistingExternalCodesAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HashSet<string>());

        _aiAnalyzerMock
            .Setup(a => a.AnalyzeOpportunityAsync(It.IsAny<Opportunity>(), It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AiAnalysisResult("Línea 1\nLínea 2\nLínea 3", 85, ["Ciberseguridad", "Cloud"]));

        _webhookMock
            .Setup(w => w.SendHighRelevanceAlertAsync(It.IsAny<Opportunity>(), rule.WebhookUrl, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var sut = CreateSut();

        // Act
        var result = await sut.RunSyncCycleAsync();

        // Assert
        result.AlertsTriggered.Should().Be(1);
        result.NewOpportunities.Should().ContainSingle(o =>
            o.ExternalCode == "HIGH-085" &&
            o.Status == OpportunityStatus.AlertSent.ToString() &&
            o.AlertDispatched);

        _webhookMock.Verify(w => w.SendHighRelevanceAlertAsync(
            It.Is<Opportunity>(o => o.RelevanceScore == 85),
            rule.WebhookUrl,
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task IngestionOrchestrator_ShouldNotTriggerWebhookAlert_WhenRelevanceScoreIsBelow75()
    {
        // Arrange
        var rule = new MonitoringRule("TI High", "software,cloud", 75);
        _ruleRepoMock.Setup(r => r.GetActiveRuleAsync(It.IsAny<CancellationToken>())).ReturnsAsync(rule);

        var payload = new ExternalTenderPayloadDto(
            "MED-060",
            "Adquisición de Licencias Básicas",
            "Compra menor de licencias ofimáticas sin desarrollo de software.",
            "Municipalidad Central");

        _tenderSourceMock.Setup(c => c.FetchLatestTendersAsync(It.IsAny<CancellationToken>())).ReturnsAsync([payload]);
        _opportunityRepoMock
            .Setup(r => r.GetExistingExternalCodesAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new HashSet<string>());

        _aiAnalyzerMock
            .Setup(a => a.AnalyzeOpportunityAsync(It.IsAny<Opportunity>(), It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AiAnalysisResult("Línea 1\nLínea 2\nLínea 3", 60, ["Licenciamiento"]));

        var sut = CreateSut();

        // Act
        var result = await sut.RunSyncCycleAsync();

        // Assert
        result.AlertsTriggered.Should().Be(0);
        result.NewOpportunities.Should().ContainSingle(o =>
            o.ExternalCode == "MED-060" &&
            o.Status == OpportunityStatus.Analyzed.ToString() &&
            !o.AlertDispatched);

        _webhookMock.Verify(w => w.SendHighRelevanceAlertAsync(
            It.IsAny<Opportunity>(),
            It.IsAny<string?>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }
}
