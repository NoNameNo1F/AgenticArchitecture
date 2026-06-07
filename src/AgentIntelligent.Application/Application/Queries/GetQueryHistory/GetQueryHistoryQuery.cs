using AgentIntelligent.Application.Abstractions;
using AgentIntelligent.Domain.Repositories;

namespace AgentIntelligent.Application.Queries.GetQueryHistory;

public sealed record GetQueryHistoryQuery(int Count = 10)
    : IQuery<IReadOnlyList<QueryHistoryItem>>;

public sealed record QueryHistoryItem
{
    public Guid SessionId { get; init; }
    public string Query { get; init; } = "";
    public string? SelectedPattern { get; init; }
    public string Status { get; init; } = "";
    public DateTime CreatedAt { get; init; }
    public DateTime? CompletedAt { get; init; }
}

public sealed class GetQueryHistoryHandler
    : IQueryHandler<GetQueryHistoryQuery, IReadOnlyList<QueryHistoryItem>>
{
    private readonly IQuerySessionRepository _repository;

    public GetQueryHistoryHandler(IQuerySessionRepository repository)
        => _repository = repository;

    public async Task<IReadOnlyList<QueryHistoryItem>> HandleAsync(
        GetQueryHistoryQuery query, CancellationToken ct)
    {
        var sessions = await _repository.GetRecentAsync(query.Count, ct);

        return sessions.Select(s => new QueryHistoryItem
        {
            SessionId       = s.Id,
            Query           = s.Query.Value,
            SelectedPattern = s.SelectedPattern,
            Status          = s.Status.ToString(),
            CreatedAt       = s.CreatedAt,
            CompletedAt     = s.CompletedAt
        }).ToList();
    }
}
