using AgentIntelligent.Domain.Aggregates;

namespace AgentIntelligent.Domain.Repositories;

/// <summary>
/// Repository port for <see cref="ChatSession"/> aggregate and its child entities.
/// </summary>
public interface IChatSessionRepository
{
    Task<ChatSession?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<ChatSession>> GetByUserIdAsync(string userId, CancellationToken ct = default);
    Task SaveAsync(ChatSession session, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);

    Task SaveTurnAsync(SessionTurn turn, CancellationToken ct = default);
    Task<IReadOnlyList<SessionTurn>> GetTurnsBySessionAsync(Guid sessionId, CancellationToken ct = default);

    Task SaveActivityEventAsync(ActivityEventRecord record, CancellationToken ct = default);
    Task<IReadOnlyList<ActivityEventRecord>> GetActivityEventsAsync(Guid sessionId, CancellationToken ct = default);
}
