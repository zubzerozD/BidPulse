using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using BidPulse.Application.Common.Interfaces;
using BidPulse.Domain.Entities;
using BidPulse.Domain.ValueObjects;
using BidPulse.Infrastructure.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace BidPulse.Infrastructure.External;

/// <summary>
/// Analizador de oportunidades con Google Gemini API y fallback heurístico inteligente sin API Key.
/// </summary>
public sealed class GeminiAiAnalyzerService(
    HttpClient httpClient,
    IOptions<GeminiOptions> options,
    ILogger<GeminiAiAnalyzerService> logger) : IAiAnalyzerService
{
    private readonly GeminiOptions _options = options.Value;

    public async Task<AiAnalysisResult> AnalyzeOpportunityAsync(
        Opportunity opportunity,
        IReadOnlyList<string> targetKeywords,
        CancellationToken ct = default)
    {
        if (!string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            var geminiResult = await TryAnalyzeWithGeminiAsync(opportunity, targetKeywords, ct);
            if (geminiResult is not null)
            {
                return geminiResult;
            }
        }

        return AnalyzeWithHeuristic(opportunity, targetKeywords);
    }

    private async Task<AiAnalysisResult?> TryAnalyzeWithGeminiAsync(
        Opportunity opportunity,
        IReadOnlyList<string> targetKeywords,
        CancellationToken ct)
    {
        try
        {
            var keywordsText = targetKeywords.Count > 0
                ? string.Join(", ", targetKeywords)
                : "software, cloud, ciberseguridad, desarrollo, .net, react, ia, datos, api";

            var prompt = $$"""
                Eres un analista senior de licitaciones B2B y compras públicas en Chile.
                Evalúa esta oportunidad frente a las palabras clave objetivo: [{{keywordsText}}].

                Título: {{opportunity.Title}}
                Organismo: {{opportunity.Organization}}
                Monto estimado: {{opportunity.EstimatedAmount?.ToString("N0") ?? "No informado"}} {{opportunity.Currency}}
                Descripción: {{opportunity.Description}}

                Responde ÚNICAMENTE un JSON válido con esta estructura exacta:
                {
                  "executiveSummary": "Exactamente 3 líneas separadas por \\n: Línea 1 alcance técnico, Línea 2 oportunidad comercial/presupuesto, Línea 3 recomendación de postulación.",
                  "relevanceScore": 0,
                  "categoryTags": ["Etiqueta1", "Etiqueta2"]
                }
                Donde relevanceScore es un entero de 0 a 100.
                """;

            var endpoint =
                $"{_options.BaseUrl.TrimEnd('/')}/v1beta/models/{_options.Model}:generateContent?key={Uri.EscapeDataString(_options.ApiKey!)}";

            var requestBody = new
            {
                contents = new[]
                {
                    new { parts = new[] { new { text = prompt } } }
                },
                generationConfig = new
                {
                    temperature = 0.2,
                    responseMimeType = "application/json"
                }
            };

            using var response = await httpClient.PostAsJsonAsync(endpoint, requestBody, ct);
            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Gemini API returned HTTP {StatusCode}. Using intelligent heuristic fallback.",
                    response.StatusCode);
                return null;
            }

            var payload = await response.Content.ReadFromJsonAsync<GeminiGenerateResponse>(cancellationToken: ct);
            var rawText = payload?.Candidates?.FirstOrDefault()?.Content?.Parts?.FirstOrDefault()?.Text;
            if (string.IsNullOrWhiteSpace(rawText))
            {
                return null;
            }

            var cleanedJson = rawText.Trim().Trim('`');
            if (cleanedJson.StartsWith("json", StringComparison.OrdinalIgnoreCase))
            {
                cleanedJson = cleanedJson[4..].Trim();
            }

            var dto = JsonSerializer.Deserialize<GeminiJsonOutput>(cleanedJson, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (dto is null || string.IsNullOrWhiteSpace(dto.ExecutiveSummary))
            {
                return null;
            }

            var clampedScore = Math.Clamp(dto.RelevanceScore, 0, 100);
            var tags = dto.CategoryTags?.Where(t => !string.IsNullOrWhiteSpace(t)).Take(5).ToList()
                ?? ["TI & Software"];

            return new AiAnalysisResult(dto.ExecutiveSummary.Trim(), clampedScore, tags, "Gemini API");
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Gemini API analysis failed. Executing local heuristic analyzer fallback.");
            return null;
        }
    }

    /// <summary>
    /// Analizador determinista de respaldo que calcula relevancia (0–100), etiquetas de rubro y un resumen ejecutivo de 3 líneas.
    /// </summary>
    public static AiAnalysisResult AnalyzeWithHeuristic(
        Opportunity opportunity,
        IReadOnlyList<string> targetKeywords)
    {
        var corpus = $"{opportunity.Title} {opportunity.Description} {opportunity.Organization}".ToLowerInvariant();
        var effectiveKeywords = targetKeywords.Count > 0
            ? targetKeywords
            : ["software", "cloud", "ciberseguridad", "desarrollo", ".net", "react", "ia", "datos", "interoperabilidad", "api", "licencias", "devops"];

        var matchedKeywords = effectiveKeywords
            .Where(k => !string.IsNullOrWhiteSpace(k) && corpus.Contains(k.Trim().ToLowerInvariant()))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        // Puntaje base según coincidencias de palabras clave + bono por presupuesto atractivo
        var score = matchedKeywords.Count switch
        {
            0 => 18,
            1 => 46,
            2 => 64,
            3 => 78,
            4 => 87,
            _ => 94
        };

        if (opportunity.EstimatedAmount >= 80_000_000m && matchedKeywords.Count >= 2)
        {
            score = Math.Min(98, score + 8);
        }
        else if (opportunity.EstimatedAmount >= 40_000_000m && matchedKeywords.Count >= 1)
        {
            score = Math.Min(95, score + 4);
        }

        score = Math.Clamp(score, 0, 100);

        var tags = InferCategoryTags(corpus, matchedKeywords);
        var amountLabel = opportunity.EstimatedAmount.HasValue
            ? $"{opportunity.EstimatedAmount.Value:N0} {opportunity.Currency}"
            : "Presupuesto por confirmar en bases";

        var matchedLabel = matchedKeywords.Count > 0
            ? string.Join(", ", matchedKeywords.Take(4))
            : "sin coincidencias tecnológicas clave";

        var recommendation = score >= 75
            ? "Alta prioridad comercial: se recomienda revisión técnica inmediata y preparación de propuesta."
            : score >= 50
                ? "Relevancia media: validar requisitos técnicos específicos y márgenes antes de postular."
                : "Baja afinidad estratégica: candidata a descarte automático para priorizar oportunidades core.";

        var line1 = $"Alcance: {opportunity.Title} para {opportunity.Organization} (Código {opportunity.ExternalCode}).";
        var line2 = $"Alineación y monto: {amountLabel}; coincidencias detectadas en [{matchedLabel}] (Score {score}/100).";
        var line3 = $"Recomendación: {recommendation}";

        var summary = $"{line1}\n{line2}\n{line3}";
        return new AiAnalysisResult(summary, score, tags, "HeuristicFallback");
    }

    private static List<string> InferCategoryTags(string corpus, List<string> matchedKeywords)
    {
        var tags = new List<string>();

        if (ContainsAny(corpus, ".net", "react", "software", "desarrollo", "web", "microservicio", "api"))
            tags.Add("Desarrollo de Software");
        if (ContainsAny(corpus, "cloud", "aws", "azure", "docker", "kubernetes", "devops"))
            tags.Add("Cloud & DevOps");
        if (ContainsAny(corpus, "ciberseguridad", "pentesting", "seguridad", "zero-trust", "jwt", "soc"))
            tags.Add("Ciberseguridad");
        if (ContainsAny(corpus, "ia", "datos", "analítica", "analytics", "bi", "machine learning"))
            tags.Add("Datos & IA");
        if (ContainsAny(corpus, "interoperabilidad", "integración", "erp", "crm"))
            tags.Add("Integración B2B");
        if (ContainsAny(corpus, "licencias", "microsoft", "saas"))
            tags.Add("Licenciamiento");

        if (tags.Count == 0)
        {
            tags.Add(matchedKeywords.Count > 0 ? "Servicios TI" : "Servicios Generales");
        }

        return tags.Take(4).ToList();
    }

    private static bool ContainsAny(string text, params string[] needles) =>
        needles.Any(n => text.Contains(n, StringComparison.OrdinalIgnoreCase));

    private sealed class GeminiGenerateResponse
    {
        [JsonPropertyName("candidates")]
        public List<GeminiCandidate>? Candidates { get; set; }
    }

    private sealed class GeminiCandidate
    {
        [JsonPropertyName("content")]
        public GeminiContent? Content { get; set; }
    }

    private sealed class GeminiContent
    {
        [JsonPropertyName("parts")]
        public List<GeminiPart>? Parts { get; set; }
    }

    private sealed class GeminiPart
    {
        [JsonPropertyName("text")]
        public string? Text { get; set; }
    }

    private sealed class GeminiJsonOutput
    {
        [JsonPropertyName("executiveSummary")]
        public string ExecutiveSummary { get; set; } = string.Empty;

        [JsonPropertyName("relevanceScore")]
        public int RelevanceScore { get; set; }

        [JsonPropertyName("categoryTags")]
        public List<string>? CategoryTags { get; set; }
    }
}
