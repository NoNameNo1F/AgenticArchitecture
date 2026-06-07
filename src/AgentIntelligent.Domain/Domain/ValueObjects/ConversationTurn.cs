namespace AgentIntelligent.Domain.ValueObjects;

/// <summary>
/// A single turn in a multi-turn conversation.
/// Role is either "user" or "assistant".
/// </summary>
public sealed record ConversationTurn(
    string Role,
    string Content,
    DateTime Timestamp);
