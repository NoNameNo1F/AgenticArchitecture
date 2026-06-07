using AgentIntelligent.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;

namespace AgentIntelligent.Application.Dispatcher;

/// <summary>
/// Simple in-process CQRS dispatcher.
/// Resolves the correct handler from the DI container at dispatch time.
/// </summary>
public sealed class InProcessDispatcher : ICommandDispatcher, IQueryDispatcher
{
    private readonly IServiceProvider _services;

    public InProcessDispatcher(IServiceProvider services)
    {
        _services = services;
    }

    public Task<TResult> DispatchAsync<TCommand, TResult>(
        TCommand command, CancellationToken ct = default)
        where TCommand : ICommand<TResult>
    {
        var handler = _services.GetRequiredService<ICommandHandler<TCommand, TResult>>();
        return handler.HandleAsync(command, ct);
    }

    Task<TResult> IQueryDispatcher.DispatchAsync<TQuery, TResult>(
        TQuery query, CancellationToken ct)
    {
        var handler = _services.GetRequiredService<IQueryHandler<TQuery, TResult>>();
        return handler.HandleAsync(query, ct);
    }
}
