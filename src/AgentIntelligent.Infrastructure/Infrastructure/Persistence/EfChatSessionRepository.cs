using AgentIntelligent.Domain.Aggregates;
using AgentIntelligent.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace AgentIntelligent.Infrastructure.Persistence;

/// <summary>
/// EF Core implementation of <see cref="IChatSessionRepository"/>.
/// </summary>
public sealed class EfChatSessionRepository : IChatSessionRepository
{
    private readonly AgentDbContext _db;

    public EfChatSessionRepository(AgentDbContext db)
    {
        _db = db;
    }

    public async Task<ChatSession?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        await _db.ChatSessions.FindAsync([id], ct);

    public async Task<IReadOnlyList<ChatSession>> GetByUserIdAsync(string userId, CancellationToken ct = default) =>
        await _db.ChatSessions
                 .Where(s => s.UserId == userId)
                 .OrderByDescending(s => s.CreatedAt)
                 .ToListAsync(ct);

    public async Task SaveAsync(ChatSession session, CancellationToken ct = default)
    {
        var entry = _db.Entry(session);
        if (entry.State == Microsoft.EntityFrameworkCore.EntityState.Detached)
            _db.ChatSessions.Add(session);
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var session = await _db.ChatSessions.FindAsync([id], ct);
        if (session is not null)
        {
            _db.ChatSessions.Remove(session);
            await _db.SaveChangesAsync(ct);
        }
    }

    public async Task SaveTurnAsync(SessionTurn turn, CancellationToken ct = default)
    {
        var entry = _db.Entry(turn);
        if (entry.State == Microsoft.EntityFrameworkCore.EntityState.Detached)
            _db.SessionTurns.Add(turn);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<SessionTurn>> GetTurnsBySessionAsync(Guid sessionId, CancellationToken ct = default) =>
        await _db.SessionTurns
                 .Where(t => t.SessionId == sessionId)
                 .OrderBy(t => t.CreatedAt)
                 .ToListAsync(ct);

    public async Task SaveActivityEventAsync(ActivityEventRecord record, CancellationToken ct = default)
    {
        _db.ActivityEventRecords.Add(record);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<ActivityEventRecord>> GetActivityEventsAsync(Guid sessionId, CancellationToken ct = default) =>
        await _db.ActivityEventRecords
                 .Where(r => r.SessionId == sessionId)
                 .OrderBy(r => r.OccurredAt)
                 .ToListAsync(ct);
}
