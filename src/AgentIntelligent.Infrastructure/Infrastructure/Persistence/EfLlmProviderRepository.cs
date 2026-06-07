using AgentIntelligent.Domain.Aggregates;
using AgentIntelligent.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace AgentIntelligent.Infrastructure.Persistence;

/// <summary>
/// EF Core implementation of ILlmProviderRepository backed by PostgreSQL.
/// </summary>
public sealed class EfLlmProviderRepository(AgentDbContext db) : ILlmProviderRepository
{
    public async Task<LlmProvider?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await db.LlmProviders.FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<IReadOnlyList<LlmProvider>> GetAllAsync(CancellationToken ct = default)
        => await db.LlmProviders
                   .OrderBy(p => p.CreatedAt)
                   .ToListAsync(ct);

    public async Task<LlmProvider?> GetDefaultActiveAsync(CancellationToken ct = default)
        => await db.LlmProviders
                   .FirstOrDefaultAsync(p => p.IsDefault && p.IsActive, ct);

    public async Task SaveAsync(LlmProvider provider, CancellationToken ct = default)
    {
        db.LlmProviders.Add(provider);
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(LlmProvider provider, CancellationToken ct = default)
    {
        db.LlmProviders.Update(provider);
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var provider = await db.LlmProviders.FindAsync([id], ct);
        if (provider is not null)
        {
            db.LlmProviders.Remove(provider);
            await db.SaveChangesAsync(ct);
        }
    }

    public async Task SetDefaultAsync(Guid id, CancellationToken ct = default)
    {
        // Clear all defaults, then set the target — atomic within one SaveChanges
        await db.LlmProviders
                .Where(p => p.IsDefault)
                .ExecuteUpdateAsync(
                    s => s.SetProperty(p => p.IsDefault, false),
                    ct);

        await db.LlmProviders
                .Where(p => p.Id == id)
                .ExecuteUpdateAsync(
                    s => s.SetProperty(p => p.IsDefault, true),
                    ct);
    }
}
