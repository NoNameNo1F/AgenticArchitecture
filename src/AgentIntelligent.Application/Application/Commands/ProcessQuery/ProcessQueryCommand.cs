using AgentIntelligent.Application.Abstractions;

namespace AgentIntelligent.Application.Commands.ProcessQuery;

/// <summary>CQRS command: submit a natural-language query to the agent pipeline.</summary>
public sealed record ProcessQueryCommand(string Query) : ICommand<ProcessQueryResult>;
