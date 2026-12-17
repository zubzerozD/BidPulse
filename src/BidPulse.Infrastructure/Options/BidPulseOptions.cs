namespace BidPulse.Infrastructure.Options;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";
    public string SecretKey { get; set; } = "BidPulse_Super_Secret_JWT_Key_For_Development_2026_Min32Chars!";
    public string Issuer { get; set; } = "BidPulse.Api";
    public string Audience { get; set; } = "BidPulse.Clients";
    public int ExpirationMinutes { get; set; } = 480;
}

public sealed class GeminiOptions
{
    public const string SectionName = "Gemini";
    public string? ApiKey { get; set; }
    public string Model { get; set; } = "gemini-2.0-flash";
    public string BaseUrl { get; set; } = "https://generativelanguage.googleapis.com";
}

public sealed class MercadoPublicoOptions
{
    public const string SectionName = "MercadoPublico";
    public string? Ticket { get; set; }
    public string ApiUrl { get; set; } = "https://api.mercadopublico.cl/servicios/v1/publico/licitaciones.json";
}

public sealed class WebhookOptions
{
    public const string SectionName = "Webhook";
    public string? Url { get; set; }
    public string ChannelName { get; set; } = "#licitaciones-alta-relevancia";
}

public sealed class IngestionOptions
{
    public const string SectionName = "Ingestion";
    public int IntervalMinutes { get; set; } = 30;
    public bool RunOnStartup { get; set; } = false;
}
