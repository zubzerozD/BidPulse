using System.Text.Json;
using System.Text.Json.Serialization;
using BidPulse.Application.Common.Interfaces;
using BidPulse.Application.DTOs;
using BidPulse.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BidPulse.Infrastructure.External;

/// <summary>
/// Cliente híbrido de ingesta: consulta la API pública de Mercado Público Chile si existe Ticket,
/// y provee un feed B2B/licitaciones chileno realista como respaldo garantizado para demos y reclutadores.
/// </summary>
public sealed class MercadoPublicoClient(
    HttpClient httpClient,
    IOptions<MercadoPublicoOptions> options,
    ILogger<MercadoPublicoClient> logger) : ITenderSourceClient
{
    private static int _syncBatchCounter;
    private readonly MercadoPublicoOptions _options = options.Value;

    public async Task<IReadOnlyList<ExternalTenderPayloadDto>> FetchLatestTendersAsync(CancellationToken ct = default)
    {
        if (!string.IsNullOrWhiteSpace(_options.Ticket))
        {
            var liveResults = await TryFetchFromMercadoPublicoAsync(_options.Ticket, ct);
            if (liveResults.Count > 0)
            {
                return liveResults;
            }
        }

        return BuildHybridFallbackFeed();
    }

    private async Task<IReadOnlyList<ExternalTenderPayloadDto>> TryFetchFromMercadoPublicoAsync(
        string ticket,
        CancellationToken ct)
    {
        try
        {
            var url = $"{_options.ApiUrl}?estado=activas&ticket={Uri.EscapeDataString(ticket)}";
            using var response = await httpClient.GetAsync(url, ct);

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Mercado Público API returned HTTP {StatusCode}. Using fallback feed.", response.StatusCode);
                return Array.Empty<ExternalTenderPayloadDto>();
            }

            var json = await response.Content.ReadAsStringAsync(ct);
            var parsed = JsonSerializer.Deserialize<MercadoPublicoResponse>(json);

            if (parsed?.Listado is null || parsed.Listado.Count == 0)
            {
                return Array.Empty<ExternalTenderPayloadDto>();
            }

            return parsed.Listado
                .Take(12)
                .Where(item => !string.IsNullOrWhiteSpace(item.CodigoExterno) && !string.IsNullOrWhiteSpace(item.Nombre))
                .Select(item => new ExternalTenderPayloadDto(
                    ExternalCode: item.CodigoExterno!,
                    Title: item.Nombre!,
                    Description: $"Licitación pública activa detectada desde Mercado Público Chile (Código {item.CodigoExterno}). Estado código: {item.CodigoEstado}.",
                    Organization: "Organismo Público de Chile (Mercado Público)",
                    EstimatedAmount: null,
                    Currency: "CLP",
                    Source: "MercadoPublico",
                    ExternalUrl: $"https://www.mercadopublico.cl/Procurement/Modules/RFB/DetailsAcquisition.aspx?qs={Uri.EscapeDataString(item.CodigoExterno!)}",
                    PublishedAtUtc: DateTime.UtcNow,
                    ClosingAtUtc: item.FechaCierre))
                .ToList();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Error querying Mercado Público API. Falling back to curated B2B feed.");
            return Array.Empty<ExternalTenderPayloadDto>();
        }
    }

    private static IReadOnlyList<ExternalTenderPayloadDto> BuildHybridFallbackFeed()
    {
        var batch = Interlocked.Increment(ref _syncBatchCounter);
        var now = DateTime.UtcNow;

        // Incluye dos códigos ya existentes en seed para demostrar deduplicación automática en cada ciclo,
        // más oportunidades nuevas del catálogo rotativo y dinámico.
        var list = new List<ExternalTenderPayloadDto>
        {
            new(
                ExternalCode: "1542-18-LP26",
                Title: "Modernización Plataforma API REST en .NET 8 y Microservicios Cloud",
                Description: "Contratación de desarrollo de software y arquitectura cloud con interoperabilidad API REST en .NET 8, contenedores Docker y seguridad JWT.",
                Organization: "Servicio de Impuestos Internos (SII)",
                EstimatedAmount: 145_000_000m,
                Currency: "CLP",
                Source: "MercadoPublico",
                ExternalUrl: "https://www.mercadopublico.cl/Procurement/Modules/RFB/DetailsAcquisition.aspx?idlicitacion=1542-18-LP26",
                PublishedAtUtc: now.AddDays(-2),
                ClosingAtUtc: now.AddDays(18)),
            new(
                ExternalCode: "2239-8-LR26",
                Title: "Suministro de Insumos de Oficina y Papelería Corporativa",
                Description: "Adquisición anual de resmas de papel, carpetas, archivadores y útiles de escritorio para oficinas regionales.",
                Organization: "Ilustre Municipalidad de Providencia",
                EstimatedAmount: 18_500_000m,
                Currency: "CLP",
                Source: "MercadoPublico",
                ExternalUrl: "https://www.mercadopublico.cl/Procurement/Modules/RFB/DetailsAcquisition.aspx?idlicitacion=2239-8-LR26",
                PublishedAtUtc: now.AddDays(-3),
                ClosingAtUtc: now.AddDays(10))
        };

        var rotatingTemplates = new[]
        {
            new ExternalTenderPayloadDto(
                ExternalCode: $"3910-{100 + batch}-LP26",
                Title: "Plataforma de Analítica de Datos con IA y Tableros React",
                Description: "Diseño e implementación de plataforma cloud de datos, modelos de IA generativa para clasificación documental, APIs en .NET y frontend en React + TypeScript con ciberseguridad Zero-Trust.",
                Organization: "Subsecretaría de Evaluación Social",
                EstimatedAmount: 185_000_000m,
                Currency: "CLP",
                Source: "MercadoPublico",
                ExternalUrl: "https://www.mercadopublico.cl/Home",
                PublishedAtUtc: now,
                ClosingAtUtc: now.AddDays(21)),
            new ExternalTenderPayloadDto(
                ExternalCode: $"4421-{200 + batch}-LE26",
                Title: "Servicio de Auditoría de Ciberseguridad, Pentesting y DevSecOps",
                Description: "Evaluación continua de vulnerabilidades, hardening de infraestructura cloud en Azure/AWS, pruebas de penetración en APIs y pipelines DevOps automatizados.",
                Organization: "Comisión para el Mercado Financiero (CMF)",
                EstimatedAmount: 92_000_000m,
                Currency: "CLP",
                Source: "MercadoPublico",
                ExternalUrl: "https://www.mercadopublico.cl/Home",
                PublishedAtUtc: now,
                ClosingAtUtc: now.AddDays(15)),
            new ExternalTenderPayloadDto(
                ExternalCode: $"5108-{300 + batch}-L126",
                Title: "Mantención de Áreas Verdes y Riego Tecnificado Sector Norte",
                Description: "Servicio mensual de jardinería, poda de árboles, mantención de césped y reparación de aspersores en parques comunales.",
                Organization: "Ilustre Municipalidad de La Florida",
                EstimatedAmount: 24_000_000m,
                Currency: "CLP",
                Source: "MercadoPublico",
                ExternalUrl: "https://www.mercadopublico.cl/Home",
                PublishedAtUtc: now,
                ClosingAtUtc: now.AddDays(12))
        };

        // En cada sync entrega 2 nuevas licitaciones variadas (1 de alto score TI y 1 de score medio/bajo)
        list.Add(rotatingTemplates[(batch - 1) % 2]);
        list.Add(rotatingTemplates[2]);

        return list;
    }

    private sealed class MercadoPublicoResponse
    {
        [JsonPropertyName("Listado")]
        public List<MercadoPublicoItem>? Listado { get; set; }
    }

    private sealed class MercadoPublicoItem
    {
        [JsonPropertyName("CodigoExterno")]
        public string? CodigoExterno { get; set; }

        [JsonPropertyName("Nombre")]
        public string? Nombre { get; set; }

        [JsonPropertyName("CodigoEstado")]
        public int CodigoEstado { get; set; }

        [JsonPropertyName("FechaCierre")]
        public DateTime? FechaCierre { get; set; }
    }
}
