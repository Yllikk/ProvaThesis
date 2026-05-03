namespace ProvaThesis.API.Options;

public sealed class OpenRouterOptions
{
    public const string SectionName = "OpenRouter";

    public string ApiKey { get; set; } = "";

    public string BaseUrl { get; set; } = "https://openrouter.ai/api/v1/";

    public string Model { get; set; } = "meta-llama/llama-3-8b-instruct";

    public int TimeoutSeconds { get; set; } = 60;
}

