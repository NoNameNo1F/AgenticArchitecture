namespace AgentIntelligent.Application.Abstractions;

/// <summary>Marker interface for all CQRS queries.</summary>
public interface IQuery<TResult> { }

public interface IQueryHandler<TQuery, TResult>
    where TQuery : IQuery<TResult>
{
    Task<TResult> HandleAsync(TQuery query, CancellationToken ct);
}
