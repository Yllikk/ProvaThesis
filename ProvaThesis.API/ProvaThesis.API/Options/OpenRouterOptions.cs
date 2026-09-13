namespace ProvaThesis.API.Options;

public sealed class OpenRouterOptions
{
    public const string SectionName = "OpenRouter";

    public string ApiKey { get; set; } = "";

    public string BaseUrl { get; set; } = "https://openrouter.ai/api/v1/";

    public string Model { get; set; } = "anthropic/claude-3.5-sonnet";

    public int TimeoutSeconds { get; set; } = 60;
}

