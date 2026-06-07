using AgentIntelligent.Application.Abstractions;
using AgentIntelligent.Application.Commands.ProcessQuery;
using AgentIntelligent.Application.Interfaces;
using AgentIntelligent.Domain.Repositories;

namespace AgentIntelligent.Application.Commands.ContinueConversation;

/// <summary>
/// Appends a new user turn to an existing <see cref="Domain.Aggregates.QuerySession"/>,
/// replays the orchestrator with the full conversation history, and persists the result.
/// </summary>
public sealed class ContinueConversationCommandHandler
    : ICommandHandler<ContinueConversationCommand, ProcessQueryResult>
{
    private static readonly IReadOnlyDictionary<string, string> PatternDescriptions =
        new Dictionary<string, string>
        {
            ["ChainOfThought"] = "Breaks the problem into explicit sequential steps. Best for analytical or explanatory questions.",
            ["ReAct"]          = "Interleaves Reasoning (Thought) with tool calls (Action) in a loop until a Final Answer is reached.",
            ["PlanAndExecute"] = "Phase 1 produces a numbered plan; Phase 2 executes each step. Best for multi-step tasks.",
            ["Reflection"]     = "Generate → Critique → Refine loop. Best for review or quality-improvement tasks."
        };

    private readonly IReasoningOrchestrator _orchestrator;
    private readonly IQuerySessionRepository _repository;

    public ContinueConversationCommandHandler(
        IReasoningOrchestrator orchestrator,
        IQuerySessionRepository repository)
    {
        _orchestrator = orchestrator;
        _repository   = repository;
    }

    public async Task<ProcessQueryResult> HandleAsync(
        ContinueConversationCommand command, CancellationToken ct)
    {
        var session = await _repository.GetByIdAsync(command.SessionId, ct)
            ?? throw new InvalidOperationException($"Session {command.SessionId} not found.");

        // Snapshot history BEFORE adding the new turn so we pass all prior turns to the LLM
        var history = session.Turns.ToList();

        session.AddUserTurn(command.Query);
        session.StartProcessing();
        await _repository.UpdateAsync(session, ct);

        var response = await _orchestrator.ProcessAsync(command.Query, history, ct);

        session.SelectPattern(response.SelectedPattern, response.SelectionReason);

        if (response.Success)
            session.Complete(response.FinalAnswer);
        else
            session.Fail(response.FinalAnswer);

        await _repository.UpdateAsync(session, ct);
        session.ClearDomainEvents();

        return new ProcessQueryResult
        {
            SessionId   = session.Id,
            Query       = session.Query.Value,
            Status      = session.Status.ToString(),
            CreatedAt   = session.CreatedAt,
            CompletedAt = session.CompletedAt,

            Orchestration = new OrchestrationDto
            {
                SelectedPattern    = response.SelectedPattern,
                SelectionReason    = response.SelectionReason,
                PatternDescription = PatternDescriptions.GetValueOrDefault(response.SelectedPattern, ""),
                AllPatterns        = PatternDescriptions.Keys.ToList()
            },

            Context = new ContextDto
            {
                EstimatedTokens     = response.EstimatedTokens,
                SystemPromptPreview = Clip(response.SystemPrompt, 500),
                Sections = response.ContextSections
                    .OrderByDescending(s => s.Priority)
                    .Select(s => new ContextSectionDto
                    {
                        Label          = s.Label,
                        Type           = s.Type,
                        Priority       = s.Priority,
                        ContentPreview = Clip(s.Content, 300)
                    })
                    .ToList()
            },

            Reasoning = new ReasoningDto
            {
                Pattern  = response.SelectedPattern,
                Answer   = response.FinalAnswer,
                Success  = response.Success,
                Metadata = response.Metadata
            }
        };
    }

    private static string Clip(string s, int max) =>
        s.Length <= max ? s : s[..max] + "…";
}
