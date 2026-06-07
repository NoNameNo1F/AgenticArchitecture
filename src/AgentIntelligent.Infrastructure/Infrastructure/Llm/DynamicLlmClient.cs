using AgentIntelligent.Domain.Repositories;
using AgenticArchitecture.Abstractions;
using AgenticArchitecture.Infrastructure;
using AgenticArchitecture.Models;
using Microsoft.Extensions.Logging;

namespace AgentIntelligent.Infrastructure.Llm;

/// <summary>
/// ILlmClient implementation that resolves the active provider at call time.
/// Reads the default active provider from <see cref="ILlmProviderRepository"/>,
/// creates the matching client via <see cref="LlmClientFactory"/>, and delegates.
/// This allows hot-swapping the LLM provider without restarting the app.
/// </summary>
public sealed class DynamicLlmClient : ILlmClient
{
    private readonly ILlmProviderRepository _providerRepository;
    private readonly ILogger<DynamicLlmClient> _logger;

    public DynamicLlmClient(
        ILlmProviderRepository providerRepository,
        ILogger<DynamicLlmClient> logger)
    {
        _providerRepository = providerRepository;
        _logger             = logger;
    }

    public async Task<string> GenerateAsync(
        string prompt,
        string systemPrompt,
        CancellationToken ct = default,
        IReadOnlyList<HistoryTurn>? history = null)
    {
        var client = await ResolveClientAsync(ct);
        return await client.GenerateAsync(prompt, systemPrompt, ct, history);
    }

    // ── Helpers ────────────────────────────────────────────────────────────

    private async Task<ILlmClient> ResolveClientAsync(CancellationToken ct)
    {
        var provider = await _providerRepository.GetDefaultActiveAsync(ct);

        if (provider is null)
        {
            _logger.LogWarning("No default active provider found — falling back to MockLlmClient.");
            return new MockLlmClient();
        }

        _logger.LogDebug("Using provider '{Name}' ({Type} / {Model})",
            provider.Name, provider.ProviderType, provider.ModelId);

        return LlmClientFactory.Create(provider);
    }
}
