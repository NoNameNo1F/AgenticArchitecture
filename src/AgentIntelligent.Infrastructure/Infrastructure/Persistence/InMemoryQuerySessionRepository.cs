using System.Collections.Concurrent;
using AgentIntelligent.Domain.Aggregates;
using AgentIntelligent.Domain.Repositories;

namespace AgentIntelligent.Infrastructure.Persistence;

/// <summary>
/// DAL — in-memory implementation of IQuerySessionRepository.
/// Thread-safe via ConcurrentDictionary.
/// Swap for an EF Core / Dapper implementation without touching Domain or Application.
/// </summary>
public sealed class InMemoryQuerySessionRepository : IQuerySessionRepository
{
    private readonly ConcurrentDictionary<Guid, QuerySession> _store = new();

    public Task<QuerySession?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        _store.TryGetValue(id, out var session);
        return Task.FromResult(session);
    }

    public Task<IReadOnlyList<QuerySession>> GetRecentAsync(
        int count = 10, CancellationToken ct = default)
    {
        var recent = _store.Values
            .OrderByDescending(s => s.CreatedAt)
            .Take(count)
            .ToList();

        return Task.FromResult<IReadOnlyList<QuerySession>>(recent);
    }

    public Task SaveAsync(QuerySession session, CancellationToken ct = default)
    {
        _store[session.Id] = session;
        return Task.CompletedTask;
    }

    public Task UpdateAsync(QuerySession session, CancellationToken ct = default)
    {
        _store[session.Id] = session;
        return Task.CompletedTask;
    }
}
