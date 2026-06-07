using AgentIntelligent.Application.Abstractions;
using AgentIntelligent.Application.Models;

namespace AgentIntelligent.Application.Queries.GetModels;

// ── Get all provider catalogs ──────────────────────────────────────────────

public sealed record GetAllModelsQuery : IQuery<IReadOnlyList<ProviderCatalog>>;

public sealed class GetAllModelsHandler
    : IQueryHandler<GetAllModelsQuery, IReadOnlyList<ProviderCatalog>>
{
    public Task<IReadOnlyList<ProviderCatalog>> HandleAsync(
        GetAllModelsQuery query, CancellationToken ct)
        => Task.FromResult(ModelCatalog.All);
}

// ── Get catalog for a single provider type ─────────────────────────────────

public sealed record GetProviderCatalogQuery(string ProviderType) : IQuery<ProviderCatalog?>;

public sealed class GetProviderCatalogHandler
    : IQueryHandler<GetProviderCatalogQuery, ProviderCatalog?>
{
    public Task<ProviderCatalog?> HandleAsync(
        GetProviderCatalogQuery query, CancellationToken ct)
        => Task.FromResult(ModelCatalog.GetByType(query.ProviderType));
}
