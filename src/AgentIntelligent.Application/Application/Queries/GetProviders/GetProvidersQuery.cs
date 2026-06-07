using AgentIntelligent.Application.Abstractions;
using AgentIntelligent.Application.Commands.Providers;
using AgentIntelligent.Domain.Repositories;

namespace AgentIntelligent.Application.Queries.GetProviders;

public sealed record GetProvidersQuery : IQuery<IReadOnlyList<ProviderResult>>;

public sealed class GetProvidersHandler
    : IQueryHandler<GetProvidersQuery, IReadOnlyList<ProviderResult>>
{
    private readonly ILlmProviderRepository _repository;

    public GetProvidersHandler(ILlmProviderRepository repository)
        => _repository = repository;

    public async Task<IReadOnlyList<ProviderResult>> HandleAsync(
        GetProvidersQuery query, CancellationToken ct)
    {
        var providers = await _repository.GetAllAsync(ct);
        return providers.Select(ProviderResult.From).ToList();
    }
}

// ─────────────────────────────────────────────────────────────────────────────

public sealed record GetProviderByIdQuery(Guid Id) : IQuery<ProviderResult?>;

public sealed class GetProviderByIdHandler
    : IQueryHandler<GetProviderByIdQuery, ProviderResult?>
{
    private readonly ILlmProviderRepository _repository;

    public GetProviderByIdHandler(ILlmProviderRepository repository)
        => _repository = repository;

    public async Task<ProviderResult?> HandleAsync(
        GetProviderByIdQuery query, CancellationToken ct)
    {
        var provider = await _repository.GetByIdAsync(query.Id, ct);
        return provider is null ? null : ProviderResult.From(provider);
    }
}
