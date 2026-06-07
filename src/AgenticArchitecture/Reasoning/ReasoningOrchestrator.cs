using AgenticArchitecture.Abstractions;
using AgenticArchitecture.Models;
using Microsoft.Extensions.Logging;

namespace AgenticArchitecture.Reasoning;

/// <summary>
/// Central entry point for the agentic pipeline:
///   1. Gathers context from all IContextProvider instances.
///   2. Selects the best IReasoner based on query characteristics.
///   3. Runs the chosen reasoner with the assembled context.
///   4. Returns a full OrchestratorResult for transparent inspection.
/// </summary>
public class ReasoningOrchestrator
{
    private readonly IEnumerable<IReasoner> _reasoners;
    private readonly IContextManager _contextManager;
    private readonly IEnumerable<IContextProvider> _contextProviders;
    private readonly ILogger<ReasoningOrchestrator> _logger;

    public ReasoningOrchestrator(
        IEnumerable<IReasoner> reasoners,
        IContextManager contextManager,
        IEnumerable<IContextProvider> contextProviders,
        ILogger<ReasoningOrchestrator> logger)
    {
        _reasoners = reasoners;
        _contextManager = contextManager;
        _contextProviders = contextProviders;
        _logger = logger;
    }

    public Task<OrchestratorResult> ProcessAsync(string userQuery, CancellationToken ct = default)
        => ProcessAsync(userQuery, [], ct);

    public async Task<OrchestratorResult> ProcessAsync(
        string userQuery,
        IReadOnlyList<HistoryTurn> history,
        CancellationToken ct = default)
    {
        _logger.LogInformation("Orchestrator received query: {Query} (history turns: {Turns})",
            userQuery, history.Count);

        // ── Step 1: Gather context ─────────────────────────────────────────
        var contextSections = new List<ContextSection>();
        foreach (var provider in _contextProviders.OrderByDescending(p => p.Priority))
        {
            var section = await provider.GatherAsync(ct);
            _contextManager.AddSection(section);
            contextSections.Add(section);
            _logger.LogInformation("Context gathered: [{Type}] {Label} (priority {Priority})",
                section.Type, section.Label, section.Priority);
        }

        var payload = _contextManager.BuildPayload([]);
        _logger.LogInformation("Context assembled — estimated {Tokens} tokens", payload.EstimatedTokens);

        // ── Step 2: Select pattern ─────────────────────────────────────────
        var (selectedPattern, selectionReason) = SelectPattern(userQuery);
        _logger.LogInformation("Selected pattern: {Pattern} — {Reason}", selectedPattern, selectionReason);

        ReasoningProgressContext.Emit(new ReasoningStep(
            "pattern_selected", $"{selectedPattern}: {selectionReason}"));

        // ── Step 3: Execute reasoning ──────────────────────────────────────
        var reasoner = _reasoners.FirstOrDefault(r => r.Pattern == selectedPattern)
            ?? _reasoners.First(); // fallback to first registered

        var request = new ReasoningRequest
        {
            Query             = userQuery,
            AdditionalContext = payload.SystemPrompt,
            History           = history
        };

        var result = await reasoner.ReasonAsync(request, ct);
        _logger.LogInformation("Reasoning complete — success: {Success}", result.Success);
        _logger.LogInformation("Reasoning outcome:\n{Answer}", result.FinalAnswer);

        return new OrchestratorResult
        {
            Query           = userQuery,
            SelectedPattern = selectedPattern,
            SelectionReason = selectionReason,
            ContextSections = contextSections,
            SystemPrompt    = payload.SystemPrompt,
            EstimatedTokens = payload.EstimatedTokens,
            ReasoningResult = result
        };
    }

    // ── Pattern selection heuristic ────────────────────────────────────────
    // A keyword-based router. Replace with an LLM call for production use.

    private static (ReasoningPattern Pattern, string Reason) SelectPattern(string query)
    {
        var q = query.ToLowerInvariant();

        // Reflection checked first: "review", "improve" must win over "implement" appearing in context words
        if (ContainsAny(q, "review", "improve", "better", "critique", "evaluate", "assess", "optimise", "optimize", "refactor", "fix"))
            return (ReasoningPattern.Reflection,
                "Query asks for quality improvement — using Generate→Critique→Refine loop");

        if (ContainsAny(q, "find", "search", "list", "fetch", "get", "retrieve", "show me", "what files", "look up"))
            return (ReasoningPattern.ReAct,
                "Query needs external information — using Reason+Act tool loop");

        if (ContainsAny(q, "plan", "build", "create", "design", "set up", "how to", "steps to", "generate", "implement a", "implement the"))
            return (ReasoningPattern.PlanAndExecute,
                "Query requires multi-step execution — splitting into Plan then Execute phases");

        return (ReasoningPattern.ChainOfThought,
            "Query requires analytical reasoning — using step-by-step Chain-of-Thought");
    }

    private static bool ContainsAny(string source, params string[] terms)
        => terms.Any(t => source.Contains(t, StringComparison.OrdinalIgnoreCase));
}
