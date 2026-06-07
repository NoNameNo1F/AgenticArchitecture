using AgentIntelligent.Domain.Aggregates;

namespace AgentIntelligent.Application.Commands.Providers;

/// <summary>Shared DTO returned by all provider write operations.</summary>
public sealed record ProviderResult
{
    public Guid Id { get; init; }
    public string Name { get; init; } = "";
    public string ProviderType { get; init; } = "";
    public string ModelId { get; init; } = "";
    public string? ApiKeyMasked { get; init; }
    public string? BaseUrl { get; init; }
    public bool IsActive { get; init; }
    public bool IsDefault { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime UpdatedAt { get; init; }

    internal static ProviderResult From(LlmProvider p) => new()
    {
        Id           = p.Id,
        Name         = p.Name,
        ProviderType = p.ProviderType.ToString(),
        ModelId      = p.ModelId,
        ApiKeyMasked = p.ApiKey?.Masked,
        BaseUrl      = p.BaseUrl,
        IsActive     = p.IsActive,
        IsDefault    = p.IsDefault,
        CreatedAt    = p.CreatedAt,
        UpdatedAt    = p.UpdatedAt
    };
}
