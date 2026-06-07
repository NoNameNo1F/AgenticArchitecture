using AgentIntelligent.Domain.Aggregates;

namespace AgentIntelligent.Domain.Repositories;

/// <summary>
/// Repository interface for LLM provider configuration.
/// Owned by the Domain layer; implementations live in Infrastructure.
/// </summary>
public interface ILlmProviderRepository
{
    Task<LlmProvider?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<LlmProvider>> GetAllAsync(CancellationToken ct = default);

    /// <summary>Returns the single active provider flagged as default, or null if none is set.</summary>
    Task<LlmProvider?> GetDefaultActiveAsync(CancellationToken ct = default);

    Task SaveAsync(LlmProvider provider, CancellationToken ct = default);
    Task UpdateAsync(LlmProvider provider, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);

    /// <summary>
    /// Atomically clears IsDefault on all providers, then sets it on <paramref name="id"/>.
    /// </summary>
    Task SetDefaultAsync(Guid id, CancellationToken ct = default);
}
