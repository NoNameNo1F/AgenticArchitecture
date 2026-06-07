using System.Collections.Concurrent;
using AgentIntelligent.Domain.Aggregates;
using AgentIntelligent.Domain.Repositories;

namespace AgentIntelligent.Infrastructure.Persistence;

/// <summary>
/// In-memory implementation of <see cref="IChatSessionRepository"/> for tests and dev without a DB.
/// </summary>
public sealed class InMemoryChatSessionRepository : IChatSessionRepository
{
    private readonly ConcurrentDictionary<Guid, ChatSession>          _sessions = new();
    private readonly ConcurrentDictionary<Guid, SessionTurn>           _turns    = new();
    private readonly ConcurrentDictionary<Guid, ActivityEventRecord>   _events   = new();

    public Task<ChatSession?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        Task.FromResult(_sessions.TryGetValue(id, out var s) ? s : null);

    public Task<IReadOnlyList<ChatSession>> GetByUserIdAsync(string userId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<ChatSession>>(
            _sessions.Values
                     .Where(s => s.UserId == userId)
                     .OrderByDescending(s => s.CreatedAt)
                     .ToList());

    public Task SaveAsync(ChatSession session, CancellationToken ct = default)
    {
        _sessions[session.Id] = session;
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        _sessions.TryRemove(id, out _);
        foreach (var turn in _turns.Values.Where(t => t.SessionId == id).ToList())
            _turns.TryRemove(turn.Id, out _);
        foreach (var evt in _events.Values.Where(e => e.SessionId == id).ToList())
            _events.TryRemove(evt.Id, out _);
        return Task.CompletedTask;
    }

    public Task SaveTurnAsync(SessionTurn turn, CancellationToken ct = default)
    {
        _turns[turn.Id] = turn;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<SessionTurn>> GetTurnsBySessionAsync(Guid sessionId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<SessionTurn>>(
            _turns.Values
                  .Where(t => t.SessionId == sessionId)
                  .OrderBy(t => t.CreatedAt)
                  .ToList());

    public Task SaveActivityEventAsync(ActivityEventRecord record, CancellationToken ct = default)
    {
        _events[record.Id] = record;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<ActivityEventRecord>> GetActivityEventsAsync(Guid sessionId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<ActivityEventRecord>>(
            _events.Values
                   .Where(e => e.SessionId == sessionId)
                   .OrderBy(e => e.OccurredAt)
                   .ToList());
}
