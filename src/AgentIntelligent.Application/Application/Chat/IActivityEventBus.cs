using System.Threading.Channels;
using AgentIntelligent.Domain.Aggregates;

namespace AgentIntelligent.Application.Chat;

/// <summary>
/// In-process pub/sub bus for agent activity events keyed by session ID.
/// The SSE endpoint subscribes; the ChatFacade and agent orchestrator publish.
/// </summary>
public interface IActivityEventBus
{
    /// <summary>Subscribe to events for a session. Returns a reader that completes when the session turn ends.</summary>
    ChannelReader<IAgentActivityEvent> Subscribe(Guid sessionId);

    /// <summary>Publish an event to all subscribers of the given session.</summary>
    void Publish(Guid sessionId, IAgentActivityEvent @event);

    /// <summary>Complete (close) the channel for a session, signalling SSE stream end.</summary>
    void Complete(Guid sessionId);
}
