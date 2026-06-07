using AgentIntelligent.Domain.ValueObjects;

namespace AgentIntelligent.Application.Interfaces;

/// <summary>
/// Application-level port (interface) that the command handler uses
/// to trigger the agentic reasoning pipeline.
/// The concrete adapter lives in Infrastructure so the Application
/// layer has zero dependency on AgenticArchitecture internals.
/// </summary>
public interface IReasoningOrchestrator
{
    Task<OrchestratorResponse> ProcessAsync(string query, CancellationToken ct);

    Task<OrchestratorResponse> ProcessAsync(
        string query,
        IReadOnlyList<ConversationTurn> history,
        CancellationToken ct);
}

public sealed record OrchestratorResponse
{
    public string SelectedPattern { get; init; } = "";
    public string SelectionReason { get; init; } = "";
    public IReadOnlyList<ContextSectionResponse> ContextSections { get; init; } = [];
    public string SystemPrompt { get; init; } = "";
    public int EstimatedTokens { get; init; }
    public string FinalAnswer { get; init; } = "";
    public bool Success { get; init; }
    public Dictionary<string, object> Metadata { get; init; } = new();
}

public sealed record ContextSectionResponse
{
    public string Label { get; init; } = "";
    public string Type { get; init; } = "";
    public int Priority { get; init; }
    public string Content { get; init; } = "";
}
