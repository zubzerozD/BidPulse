using System.Net.Http.Json;
using BidPulse.Application.Common.Interfaces;
using BidPulse.Domain.Entities;
using BidPulse.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BidPulse.Infrastructure.External;

/// <summary>
/// Despacha alertas de alta relevancia hacia Discord/Slack vía Webhook (o registro estructurado en modo demo).
/// </summary>
public sealed class WebhookAlertService(
    HttpClient httpClient,
    IOptions<WebhookOptions> options,
    ILogger<WebhookAlertService> logger) : IWebhookAlertService
{
    private readonly WebhookOptions _options = options.Value;

    public async Task<bool> SendHighRelevanceAlertAsync(
        Opportunity opportunity,
        string? customWebhookUrl,
        CancellationToken ct = default)
    {
        var targetUrl = !string.IsNullOrWhiteSpace(customWebhookUrl)
            ? customWebhookUrl
            : _options.Url;

        var payload = BuildDiscordSlackCompatiblePayload(opportunity);

        if (string.IsNullOrWhiteSpace(targetUrl))
        {
            logger.LogInformation(
                "[WEBHOOK ALERT DISPATCHED] Channel={Channel} | Code={Code} | Score={Score} | Title={Title}",
                _options.ChannelName, opportunity.ExternalCode, opportunity.RelevanceScore, opportunity.Title);
            return true;
        }

        try
        {
            using var response = await httpClient.PostAsJsonAsync(targetUrl, payload, ct);
            if (response.IsSuccessStatusCode)
            {
                logger.LogInformation(
                    "Webhook alert delivered for {ExternalCode} (Score {Score}) -> HTTP {StatusCode}",
                    opportunity.ExternalCode, opportunity.RelevanceScore, (int)response.StatusCode);
                return true;
            }

            logger.LogWarning(
                "Webhook endpoint returned HTTP {StatusCode} for {ExternalCode}.",
                response.StatusCode, opportunity.ExternalCode);
            return false;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to deliver Webhook alert for {ExternalCode}.", opportunity.ExternalCode);
            return false;
        }
    }

    private static object BuildDiscordSlackCompatiblePayload(Opportunity opportunity)
    {
        var amount = opportunity.EstimatedAmount.HasValue
            ? $"{opportunity.EstimatedAmount.Value:N0} {opportunity.Currency}"
            : "Por definir";

        var summary = opportunity.ExecutiveSummary ?? opportunity.Description;
        var headline = $"🚀 **Nueva Licitación Alta Relevancia ({opportunity.RelevanceScore}/100)** — `{opportunity.ExternalCode}`";

        return new
        {
            content = headline,
            text = $"{headline}\n*{opportunity.Title}* ({opportunity.Organization})\n{summary}",
            embeds = new[]
            {
                new
                {
                    title = opportunity.Title,
                    description = summary,
                    color = 3066993,
                    fields = new object[]
                    {
                        new { name = "Código", value = opportunity.ExternalCode, inline = true },
                        new { name = "Score IA", value = $"{opportunity.RelevanceScore}/100", inline = true },
                        new { name = "Monto Est.", value = amount, inline = true },
                        new { name = "Organismo", value = opportunity.Organization, inline = false },
                        new { name = "Rubros", value = string.Join(", ", opportunity.GetCategoryTags()), inline = false }
                    },
                    timestamp = DateTime.UtcNow.ToString("O")
                }
            }
        };
    }
}
