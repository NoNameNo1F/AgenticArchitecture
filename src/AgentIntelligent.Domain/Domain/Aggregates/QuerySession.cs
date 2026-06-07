using AgentIntelligent.Domain.Events;
using AgentIntelligent.Domain.Exceptions;
using AgentIntelligent.Domain.ValueObjects;

namespace AgentIntelligent.Domain.Aggregates;

public enum QuerySessionStatus { Pending, Processing, Completed, Failed }

/// <summary>
/// Aggregate root that tracks the full lifecycle of a single agent query session,
/// including the complete multi-turn conversation history.
/// Raises domain events at each state transition.
/// </summary>
public sealed class QuerySession
{
    private readonly List<IDomainEvent> _domainEvents = [];
    private readonly List<ConversationTurn> _turns = [];

    public Guid Id { get; private set; }
    public QueryText Query { get; private set; } = null!;
    public string? SelectedPattern { get; private set; }
    public string? SelectionReason { get; private set; }
    public string? FinalAnswer { get; private set; }
    public string? ErrorMessage { get; private set; }
    public QuerySessionStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }

    /// <summary>Full ordered conversation history for this session.</summary>
    public IReadOnlyList<ConversationTurn> Turns => _turns.AsReadOnly();

    public IReadOnlyList<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    private QuerySession() { }

    // ── Factory ────────────────────────────────────────────────────────────

    public static QuerySession Create(string rawQuery)
    {
        var session = new QuerySession
        {
            Id        = Guid.NewGuid(),
            Query     = new QueryText(rawQuery),
            Status    = QuerySessionStatus.Pending,
            CreatedAt = DateTime.UtcNow
        };
        // Seed the first user turn
        session._turns.Add(new ConversationTurn("user", rawQuery, session.CreatedAt));
        session.Raise(new QueryReceivedEvent(session.Id, rawQuery));
        return session;
    }

    // ── State transitions ──────────────────────────────────────────────────

    public void StartProcessing()
    {
        Guard(QuerySessionStatus.Pending, "start processing");
        Status = QuerySessionStatus.Processing;
    }

    public void SelectPattern(string pattern, string reason)
    {
        if (Status != QuerySessionStatus.Processing)
            throw new DomainException("Pattern can only be selected while processing.");
        SelectedPattern = pattern;
        SelectionReason = reason;
        Raise(new PatternSelectedEvent(Id, pattern, reason));
    }

    public void Complete(string answer)
    {
        Guard(QuerySessionStatus.Processing, "complete");
        FinalAnswer   = answer;
        Status        = QuerySessionStatus.Completed;
        CompletedAt   = DateTime.UtcNow;
        // Append the assistant's answer to the conversation history
        _turns.Add(new ConversationTurn("assistant", answer, CompletedAt.Value));
        Raise(new ReasoningCompletedEvent(Id, answer, true));
    }

    public void Fail(string error)
    {
        if (Status is QuerySessionStatus.Completed or QuerySessionStatus.Failed)
            throw new DomainException("Session already finalised.");
        ErrorMessage = error;
        Status       = QuerySessionStatus.Failed;
        CompletedAt  = DateTime.UtcNow;
        Raise(new ReasoningCompletedEvent(Id, error, false));
    }

    /// <summary>
    /// Append a new user turn and reset status to Pending so the session
    /// can accept another ProcessAsync call (multi-turn continuation).
    /// </summary>
    public void AddUserTurn(string content)
    {
        if (Status == QuerySessionStatus.Failed)
            throw new DomainException("Cannot continue a failed session.");

        _turns.Add(new ConversationTurn("user", content, DateTime.UtcNow));
        // Update the query to the latest user message for display purposes
        Query  = new QueryText(content);
        Status = QuerySessionStatus.Pending;
        Raise(new QueryReceivedEvent(Id, content));
    }

    public void ClearDomainEvents() => _domainEvents.Clear();

    private void Guard(QuerySessionStatus required, string action)
    {
        if (Status != required)
            throw new DomainException(
                $"Cannot {action}: session is in '{Status}' state (expected '{required}').");
    }

    private void Raise(IDomainEvent @event) => _domainEvents.Add(@event);
}
