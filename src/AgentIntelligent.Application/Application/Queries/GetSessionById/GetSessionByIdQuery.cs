using AgentIntelligent.Application.Abstractions;
using AgentIntelligent.Domain.Repositories;

namespace AgentIntelligent.Application.Queries.GetSessionById;

public sealed record GetSessionByIdQuery(Guid SessionId)
    : IQuery<SessionDetailItem?>;

public sealed record SessionDetailItem
{
    public Guid SessionId { get; init; }
    public string Query { get; init; } = "";
    public string? SelectedPattern { get; init; }
    public string? SelectionReason { get; init; }
    public string? FinalAnswer { get; init; }
    public string? ErrorMessage { get; init; }
    public string Status { get; init; } = "";
    public DateTime CreatedAt { get; init; }
    public DateTime? CompletedAt { get; init; }
    public IReadOnlyList<ConversationTurnDto> Turns { get; init; } = [];
}

public sealed record ConversationTurnDto(string Role, string Content, DateTime Timestamp);

public sealed class GetSessionByIdHandler
    : IQueryHandler<GetSessionByIdQuery, SessionDetailItem?>
{
    private readonly IQuerySessionRepository _repository;

    public GetSessionByIdHandler(IQuerySessionRepository repository)
        => _repository = repository;

    public async Task<SessionDetailItem?> HandleAsync(
        GetSessionByIdQuery query, CancellationToken ct)
    {
        var session = await _repository.GetByIdAsync(query.SessionId, ct);
        if (session is null) return null;

        return new SessionDetailItem
        {
            SessionId       = session.Id,
            Query           = session.Query.Value,
            SelectedPattern = session.SelectedPattern,
            SelectionReason = session.SelectionReason,
            FinalAnswer     = session.FinalAnswer,
            ErrorMessage    = session.ErrorMessage,
            Status          = session.Status.ToString(),
            CreatedAt       = session.CreatedAt,
            CompletedAt     = session.CompletedAt,
            Turns           = session.Turns
                .Select(t => new ConversationTurnDto(t.Role, t.Content, t.Timestamp))
                .ToList()
        };
    }
}
