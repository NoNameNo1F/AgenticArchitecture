using AgentIntelligent.Domain.Aggregates;

namespace AgentIntelligent.Domain.Repositories;

/// <summary>
/// Repository interface owned by the Domain layer.
/// Concrete implementations live in Infrastructure (DAL).
/// </summary>
public interface IQuerySessionRepository
{
    Task<QuerySession?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<QuerySession>> GetRecentAsync(int count = 10, CancellationToken ct = default);
    Task SaveAsync(QuerySession session, CancellationToken ct = default);
    Task UpdateAsync(QuerySession session, CancellationToken ct = default);
}
