using AgentIntelligent.Domain.Exceptions;
using AgentIntelligent.Domain.ValueObjects;

namespace AgentIntelligent.Domain.Aggregates;

public enum ProviderType { Mock, Anthropic, OpenAI, Gemini, Zhipu, Ollama }

/// <summary>
/// Aggregate root representing a configured LLM provider.
/// Stores the provider type, model identifier, API key, and active/default flags.
/// BaseUrl is auto-populated from <see cref="ProviderDefaults"/> when not supplied.
/// </summary>
public sealed class LlmProvider
{
    public Guid Id { get; private set; }
    public string Name { get; private set; } = "";
    public ProviderType ProviderType { get; private set; }
    public ApiKey? ApiKey { get; private set; }
    public string ModelId { get; private set; } = "";
    public string? BaseUrl { get; private set; }
    public bool IsActive { get; private set; }
    public bool IsDefault { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    private LlmProvider() { }

    // ── Factory ────────────────────────────────────────────────────────────

    public static LlmProvider Create(
        string name,
        ProviderType providerType,
        string modelId,
        string? apiKey  = null,
        string? baseUrl = null,
        bool isDefault  = false)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Provider name cannot be empty.");
        if (string.IsNullOrWhiteSpace(modelId))
            throw new DomainException("Model ID cannot be empty.");
        if (providerType != ProviderType.Mock && string.IsNullOrWhiteSpace(apiKey))
            throw new DomainException($"API key is required for provider type '{providerType}'.");

        // Auto-fill base URL from catalogue defaults when caller doesn't override it
        var resolvedBaseUrl = string.IsNullOrWhiteSpace(baseUrl)
            ? ProviderDefaults.GetBaseUrl(providerType)
            : baseUrl.Trim();

        return new LlmProvider
        {
            Id           = Guid.NewGuid(),
            Name         = name.Trim(),
            ProviderType = providerType,
            ModelId      = modelId.Trim(),
            ApiKey       = string.IsNullOrWhiteSpace(apiKey) ? null : new ApiKey(apiKey),
            BaseUrl      = resolvedBaseUrl,
            IsActive     = true,
            IsDefault    = isDefault,
            CreatedAt    = DateTime.UtcNow,
            UpdatedAt    = DateTime.UtcNow
        };
    }

    // ── Mutations ──────────────────────────────────────────────────────────

    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Provider name cannot be empty.");
        Name      = name.Trim();
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdateModel(string modelId)
    {
        if (string.IsNullOrWhiteSpace(modelId))
            throw new DomainException("Model ID cannot be empty.");
        ModelId   = modelId.Trim();
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdateApiKey(string apiKey)
    {
        if (ProviderType == ProviderType.Mock)
            throw new DomainException("Mock provider does not use an API key.");
        ApiKey    = new ApiKey(apiKey);
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdateBaseUrl(string? baseUrl)
    {
        BaseUrl   = baseUrl?.Trim();
        UpdatedAt = DateTime.UtcNow;
    }

    public void Activate()   { IsActive = true;  UpdatedAt = DateTime.UtcNow; }
    public void Deactivate() { IsActive = false; UpdatedAt = DateTime.UtcNow; }

    public void SetDefault(bool value) { IsDefault = value; UpdatedAt = DateTime.UtcNow; }
}
