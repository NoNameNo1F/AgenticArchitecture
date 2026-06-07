namespace AgentIntelligent.Domain.Aggregates;

/// <summary>
/// Well-known base URLs and default model IDs for each provider type.
/// Consumed by <see cref="LlmProvider.Create"/> to auto-fill BaseUrl,
/// and by the Application layer model catalogue to help the UI.
/// </summary>
public static class ProviderDefaults
{
    /// <summary>Returns the canonical base URL for a provider, or null for Mock.</summary>
    public static string? GetBaseUrl(ProviderType type) => type switch
    {
        ProviderType.Anthropic => "https://api.anthropic.com",
        ProviderType.OpenAI    => "https://api.openai.com/v1",
        ProviderType.Gemini    => "https://generativelanguage.googleapis.com",
        ProviderType.Zhipu     => "https://open.bigmodel.cn/api/paas/v4",
        ProviderType.Ollama    => "http://localhost:11434",
        ProviderType.Mock      => null,
        _                      => null
    };

    /// <summary>Returns the recommended default model ID for a provider.</summary>
    public static string GetDefaultModelId(ProviderType type) => type switch
    {
        ProviderType.Anthropic => "claude-sonnet-4-5-20251022",
        ProviderType.OpenAI    => "gpt-4o",
        ProviderType.Gemini    => "gemini-2.0-flash",
        ProviderType.Zhipu     => "glm-4-plus",
        ProviderType.Ollama    => "llama3.2",
        ProviderType.Mock      => "mock-v1",
        _                      => "unknown"
    };
}
