namespace AgentIntelligent.Domain.Aggregates;

/// <summary>
/// Represents a typed activity event published by the agent orchestrator
/// during a reasoning turn. Events are streamed to the browser via SSE
/// and also persisted as <see cref="ActivityEventRecord"/> for replay.
/// </summary>
public interface IAgentActivityEvent
{
    /// <summary>One of: activity.start, activity.step, activity.tool_call, activity.tool_result, activity.complete, activity.error</summary>
    string Type { get; }
    Guid SessionId { get; }
    int StepIndex { get; }
    string Label { get; }
    string? Detail { get; }
    DateTime Timestamp { get; }
}

/// <summary>Default implementation used by the application layer.</summary>
public sealed record AgentActivityEvent(
    string Type,
    Guid SessionId,
    int StepIndex,
    string Label,
    string? Detail,
    DateTime Timestamp) : IAgentActivityEvent;
