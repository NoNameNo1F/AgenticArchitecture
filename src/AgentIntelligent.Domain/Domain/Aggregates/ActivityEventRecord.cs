namespace AgentIntelligent.Domain.Aggregates;

/// <summary>
/// Persisted record of a single agent activity event within a session turn.
/// Mirrors the fields of <see cref="IAgentActivityEvent"/> for replay capability.
/// </summary>
public sealed class ActivityEventRecord
{
    public Guid Id { get; private set; }
    public Guid SessionId { get; private set; }
    public Guid? TurnId { get; private set; }
    public string EventType { get; private set; } = "";
    public int StepIndex { get; private set; }
    public string Label { get; private set; } = "";
    public string? Detail { get; private set; }
    public DateTime OccurredAt { get; private set; }

    private ActivityEventRecord() { }

    public static ActivityEventRecord Create(
        Guid sessionId,
        Guid? turnId,
        string eventType,
        int stepIndex,
        string label,
        string? detail = null)
    {
        return new ActivityEventRecord
        {
            Id         = Guid.NewGuid(),
            SessionId  = sessionId,
            TurnId     = turnId,
            EventType  = eventType,
            StepIndex  = stepIndex,
            Label      = label,
            Detail     = detail,
            OccurredAt = DateTime.UtcNow
        };
    }
}
