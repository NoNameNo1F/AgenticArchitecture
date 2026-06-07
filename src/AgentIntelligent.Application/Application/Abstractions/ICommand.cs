namespace AgentIntelligent.Application.Abstractions;

/// <summary>Marker interface for all CQRS commands.</summary>
public interface ICommand<TResult> { }

public interface ICommandHandler<TCommand, TResult>
    where TCommand : ICommand<TResult>
{
    Task<TResult> HandleAsync(TCommand command, CancellationToken ct);
}
