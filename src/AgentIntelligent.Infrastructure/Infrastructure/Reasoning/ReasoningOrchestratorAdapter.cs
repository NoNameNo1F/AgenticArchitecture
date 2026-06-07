using AgentIntelligent.Application.Interfaces;
using AgentIntelligent.Domain.ValueObjects;
using AgenticArchitecture.Models;
using AgenticArchitecture.Reasoning;

namespace AgentIntelligent.Infrastructure.Reasoning;

/// <summary>
/// Infrastructure adapter: implements the Application port (IReasoningOrchestrator)
/// by delegating to the AgenticArchitecture core library.
/// The Application layer never references AgenticArchitecture directly —
/// it only knows about IReasoningOrchestrator (Dependency Inversion Principle).
/// </summary>
public sealed class ReasoningOrchestratorAdapter : IReasoningOrchestrator
{
    private readonly ReasoningOrchestrator _inner;

    public ReasoningOrchestratorAdapter(ReasoningOrchestrator inner)
        => _inner = inner;

    public Task<OrchestratorResponse> ProcessAsync(string query, CancellationToken ct)
        => ProcessAsync(query, [], ct);

    public async Task<OrchestratorResponse> ProcessAsync(
        string query,
        IReadOnlyList<ConversationTurn> history,
        CancellationToken ct)
    {
        var historyTurns = history
            .Select(t => new HistoryTurn(t.Role, t.Content))
            .ToList();

        var result = await _inner.ProcessAsync(query, historyTurns, ct);

        return MapResponse(result);
    }

    private static OrchestratorResponse MapResponse(OrchestratorResult result)
        => new()
        {
            SelectedPattern = result.SelectedPattern.ToString(),
            SelectionReason = result.SelectionReason,
            SystemPrompt    = result.SystemPrompt,
            EstimatedTokens = result.EstimatedTokens,
            FinalAnswer     = result.ReasoningResult.FinalAnswer,
            Success         = result.ReasoningResult.Success,
            Metadata        = result.ReasoningResult.Metadata,
            ContextSections = result.ContextSections
                .Select(s => new ContextSectionResponse
                {
                    Label    = s.Label,
                    Type     = s.Type.ToString(),
                    Priority = s.Priority,
                    Content  = s.Content
                })
                .ToList()
        };
}
