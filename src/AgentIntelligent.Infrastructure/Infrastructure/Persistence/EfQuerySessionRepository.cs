using AgentIntelligent.Domain.Aggregates;
using AgentIntelligent.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace AgentIntelligent.Infrastructure.Persistence;

/// <summary>
/// EF Core implementation of IQuerySessionRepository backed by PostgreSQL.
/// </summary>
public sealed class EfQuerySessionRepository(AgentDbContext db) : IQuerySessionRepository
{
    public async Task<QuerySession?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await db.QuerySessions
                   .Include("_turns")
                   .FirstOrDefaultAsync(s => s.Id == id, ct);

    public async Task<IReadOnlyList<QuerySession>> GetRecentAsync(
        int count = 10, CancellationToken ct = default)
        => await db.QuerySessions
                   .Include("_turns")
                   .OrderByDescending(s => s.CreatedAt)
                   .Take(count)
                   .ToListAsync(ct);

    public async Task SaveAsync(QuerySession session, CancellationToken ct = default)
    {
        db.QuerySessions.Add(session);
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(QuerySession session, CancellationToken ct = default)
    {
        db.QuerySessions.Update(session);
        await db.SaveChangesAsync(ct);
    }
}
