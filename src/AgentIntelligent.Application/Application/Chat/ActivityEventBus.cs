using System.Collections.Concurrent;
using System.Threading.Channels;
using AgentIntelligent.Domain.Aggregates;
using Microsoft.Extensions.Logging;

namespace AgentIntelligent.Application.Chat;

/// <summary>
/// In-process implementation of <see cref="IActivityEventBus"/>.
/// Uses a bounded <see cref="Channel{T}"/> per session (capacity 500, DropOldest on overflow).
/// Registered as a singleton so all request pipelines share the same channels.
/// </summary>
public sealed class ActivityEventBus : IActivityEventBus
{
    private readonly ConcurrentDictionary<Guid, Channel<IAgentActivityEvent>> _channels = new();
    private readonly ILogger<ActivityEventBus> _logger;

    public ActivityEventBus(ILogger<ActivityEventBus> logger)
    {
        _logger = logger;
    }

    public ChannelReader<IAgentActivityEvent> Subscribe(Guid sessionId)
    {
        var channel = _channels.GetOrAdd(sessionId, _ => CreateChannel());
        return channel.Reader;
    }

    public void Publish(Guid sessionId, IAgentActivityEvent @event)
    {
        if (!_channels.TryGetValue(sessionId, out var channel))
        {
            // Create on first publish so producer doesn't need to subscribe first
            channel = _channels.GetOrAdd(sessionId, _ => CreateChannel());
        }

        if (!channel.Writer.TryWrite(@event))
            _logger.LogWarning("ActivityEventBus: dropped event for session {SessionId} (channel full)", sessionId);
    }

    public void Complete(Guid sessionId)
    {
        if (_channels.TryRemove(sessionId, out var channel))
            channel.Writer.TryComplete();
    }

    private static Channel<IAgentActivityEvent> CreateChannel() =>
        Channel.CreateBounded<IAgentActivityEvent>(new BoundedChannelOptions(500)
        {
            FullMode     = BoundedChannelFullMode.DropOldest,
            SingleReader = false,
            SingleWriter = false
        });
}
