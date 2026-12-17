using BidPulse.Application.Common.Interfaces;
using BidPulse.Application.DTOs;
using BidPulse.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BidPulse.Api.Controllers;

[ApiController]
[Route("api/jobs")]
[Authorize(Roles = "Admin")]
[Produces("application/json")]
public sealed class JobsController(
    IIngestionOrchestrator ingestionOrchestrator,
    IMonitoringRuleService ruleService) : ControllerBase
{
    /// <summary>
    /// Dispara manualmente el ciclo inmediato de ingesta, deduplicación, scoring IA y alertas Webhook (Solo Admin).
    /// </summary>
    [HttpPost("sync")]
    [ProducesResponseType(typeof(SyncResultDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<SyncResultDto>> TriggerSync(CancellationToken ct)
    {
        var result = await ingestionOrchestrator.RunSyncCycleAsync(ct);
        return Ok(result);
    }

    /// <summary>
    /// Obtiene la regla activa de monitoreo (palabras clave, umbral de score IA y Webhook).
    /// </summary>
    [HttpGet("rules")]
    [ProducesResponseType(typeof(MonitoringRuleDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<MonitoringRuleDto>> GetActiveRule(CancellationToken ct)
    {
        var rule = await ruleService.GetActiveRuleAsync(ct);
        return Ok(rule);
    }

    /// <summary>
    /// Actualiza las palabras clave, el umbral de alerta y la URL de Webhook (Solo Admin).
    /// </summary>
    [HttpPut("rules")]
    [ProducesResponseType(typeof(MonitoringRuleDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<MonitoringRuleDto>> UpdateActiveRule(
        [FromBody] UpdateMonitoringRuleRequest request,
        CancellationToken ct)
    {
        var updated = await ruleService.UpdateActiveRuleAsync(request, ct);
        return Ok(updated);
    }
}
