using AgentIntelligent.Application.Abstractions;
using AgentIntelligent.Application.Commands.ProcessQuery;

namespace AgentIntelligent.Application.Commands.ContinueConversation;

/// <summary>CQRS command: append a new user turn to an existing session and run the agent.</summary>
public sealed record ContinueConversationCommand(
    Guid SessionId,
    string Query) : ICommand<ProcessQueryResult>;
