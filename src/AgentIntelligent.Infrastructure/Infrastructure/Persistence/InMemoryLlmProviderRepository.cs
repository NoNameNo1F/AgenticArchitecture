using System.Collections.Concurrent;
using AgentIntelligent.Domain.Aggregates;
using AgentIntelligent.Domain.Repositories;

namespace AgentIntelligent.Infrastructure.Persistence;

/// <summary>
/// DAL — in-memory implementation of ILlmProviderRepository.
/// Thread-safe. Swap for SQL/NoSQL without touching Domain or Application.
/// </summary>
public sealed class InMemoryLlmProviderRepository : ILlmProviderRepository
{
    private readonly ConcurrentDictionary<Guid, LlmProvider> _store = new();

    public Task<LlmProvider?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        _store.TryGetValue(id, out var provider);
        return Task.FromResult(provider);
    }

    public Task<IReadOnlyList<LlmProvider>> GetAllAsync(CancellationToken ct = default)
    {
        var all = _store.Values.OrderBy(p => p.CreatedAt).ToList();
        return Task.FromResult<IReadOnlyList<LlmProvider>>(all);
    }

    public Task<LlmProvider?> GetDefaultActiveAsync(CancellationToken ct = default)
    {
        var provider = _store.Values
            .FirstOrDefault(p => p.IsDefault && p.IsActive);
        return Task.FromResult(provider);
    }

    public Task SaveAsync(LlmProvider provider, CancellationToken ct = default)
    {
        _store[provider.Id] = provider;
        return Task.CompletedTask;
    }

    public Task UpdateAsync(LlmProvider provider, CancellationToken ct = default)
    {
        _store[provider.Id] = provider;
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        _store.TryRemove(id, out _);
        return Task.CompletedTask;
    }

    public Task SetDefaultAsync(Guid id, CancellationToken ct = default)
    {
        // Clear IsDefault on all, then set it on the target — internal mutator
        foreach (var p in _store.Values)
            p.SetDefault(false);

        if (_store.TryGetValue(id, out var target))
            target.SetDefault(true);

        return Task.CompletedTask;
    }
}
