namespace AgentIntelligent.Domain.Events;

/// <summary>Marker interface for all domain events.</summary>
public interface IDomainEvent
{
    Guid EventId { get; }
    DateTime OccurredAt { get; }
}
