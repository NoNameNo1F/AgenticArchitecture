using AgentIntelligent.Domain.Aggregates;
using AgenticArchitecture.Abstractions;
using AgenticArchitecture.Infrastructure;

namespace AgentIntelligent.Infrastructure.Llm;

/// <summary>
/// Factory that maps an <see cref="LlmProvider"/> aggregate to the matching
/// <see cref="ILlmClient"/> implementation.
/// Add a new case here when a provider SDK is integrated.
/// </summary>
public static class LlmClientFactory
{
    public static ILlmClient Create(LlmProvider provider) =>
        provider.ProviderType switch
        {
            ProviderType.Mock      => new MockLlmClient(),
            ProviderType.Anthropic => new AnthropicLlmClient(provider.ApiKey!.Value, provider.ModelId),

            ProviderType.OpenAI  => new OpenAiLlmClient(
                provider.ApiKey!.Value,
                provider.ModelId),

            ProviderType.Gemini  => throw new NotSupportedException(
                "Google Gemini provider is not yet integrated. " +
                "Add the Google.Cloud.AIPlatform SDK and implement a GeminiLlmClient in Infrastructure."),

            ProviderType.Zhipu   => new OpenAiLlmClient(
                provider.ApiKey!.Value,
                provider.ModelId,
                provider.BaseUrl ?? "https://open.bigmodel.cn/api/paas/v4"),

            ProviderType.Ollama  => new OllamaLlmClient(
                provider.BaseUrl ?? "http://localhost:11434",
                provider.ModelId),

            _ => throw new ArgumentOutOfRangeException(
                nameof(provider.ProviderType),
                $"Unknown provider type: {provider.ProviderType}")
        };
}
