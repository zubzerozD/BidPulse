using BidPulse.Application.Common.Interfaces;
using BidPulse.Application.Common.Models;
using BidPulse.Application.DTOs;
using BidPulse.Application.Services;
using BidPulse.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BidPulse.Api.Controllers;

[ApiController]
[Route("api/opportunities")]
[Authorize(Roles = "Admin,Analyst")]
[Produces("application/json")]
public sealed class OpportunitiesController(
    IOpportunityService opportunityService,
    IIngestionOrchestrator ingestionOrchestrator) : ControllerBase
{
    /// <summary>
    /// Listado paginado de oportunidades con filtros por puntaje mínimo IA, estado y texto libre.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<OpportunitySummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<OpportunitySummaryDto>>> GetOpportunities(
        [FromQuery] int? minScore,
        [FromQuery] OpportunityStatus? status,
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 12,
        CancellationToken ct = default)
    {
        var query = new OpportunityFilterQuery(minScore, status, search, page, pageSize);
        var result = await opportunityService.GetOpportunitiesAsync(query, ct);
        return Ok(result);
    }

    /// <summary>
    /// Obtiene métricas agregadas para el dashboard ejecutivo.
    /// </summary>
    [HttpGet("stats")]
    [ProducesResponseType(typeof(DashboardMetricsDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<DashboardMetricsDto>> GetStats(CancellationToken ct)
    {
        var stats = await opportunityService.GetMetricsAsync(ct);
        return Ok(stats);
    }

    /// <summary>
    /// Obtiene el detalle completo de una oportunidad y su resumen ejecutivo de 3 líneas generado por IA.
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(OpportunityDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OpportunityDetailDto>> GetById(Guid id, CancellationToken ct)
    {
        var detail = await opportunityService.GetOpportunityByIdAsync(id, ct);
        return Ok(detail);
    }

    /// <summary>
    /// Actualiza el estado operativo de una oportunidad (New, Analyzed, AlertSent, Discarded).
    /// </summary>
    [HttpPatch("{id:guid}/status")]
    [ProducesResponseType(typeof(OpportunityDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OpportunityDetailDto>> UpdateStatus(
        Guid id,
        [FromBody] UpdateStatusRequest request,
        CancellationToken ct)
    {
        var updated = await opportunityService.UpdateStatusAsync(id, request, ct);
        return Ok(updated);
    }

    /// <summary>
    /// Endpoint de ingesta externa (Admin): permite conectar scrapers Python/Node o inyectar licitaciones manualmente.
    /// </summary>
    [HttpPost("ingest")]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(OpportunityDetailDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OpportunityDetailDto>> IngestExternal(
        [FromBody] ExternalTenderPayloadDto payload,
        CancellationToken ct)
    {
        var created = await ingestionOrchestrator.IngestSingleAsync(payload, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }
}
