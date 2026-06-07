using AgentIntelligent.Application.Abstractions;

namespace AgentIntelligent.Application.Queries.GetPatterns;

public sealed record GetPatternsQuery : IQuery<IReadOnlyList<PatternInfo>>;

public sealed record PatternInfo
{
    public string Name { get; init; } = "";
    public string Description { get; init; } = "";
    public string WhenToUse { get; init; } = "";
    public string[] Phases { get; init; } = [];
    public string[] TriggerKeywords { get; init; } = [];
}

/// <summary>
/// Returns static metadata about all supported reasoning patterns.
/// No I/O needed — pure application knowledge.
/// </summary>
public sealed class GetPatternsHandler
    : IQueryHandler<GetPatternsQuery, IReadOnlyList<PatternInfo>>
{
    private static readonly IReadOnlyList<PatternInfo> Patterns =
    [
        new()
        {
            Name        = "Reflection",
            Description = "Iterative self-improvement: generate an initial answer, critique it, then produce a refined version.",
            WhenToUse   = "Review, optimisation, or quality-improvement tasks.",
            Phases      = ["InitialAnswer", "Critique", "RefinedAnswer"],
            TriggerKeywords = ["review", "improve", "better", "critique", "evaluate", "refactor", "optimize", "fix"]
        },
        new()
        {
            Name        = "ReAct",
            Description = "Interleaves Reasoning (Thought) with tool calls (Action) in a loop until a Final Answer is reached.",
            WhenToUse   = "Queries that need external data from tools (file search, code analysis, DB).",
            Phases      = ["Thought", "Action", "Observation", "FinalAnswer"],
            TriggerKeywords = ["find", "search", "list", "fetch", "get", "retrieve", "show me", "look up"]
        },
        new()
        {
            Name        = "PlanAndExecute",
            Description = "Phase 1 uses an LLM planner to build a numbered plan; Phase 2 executes each step sequentially.",
            WhenToUse   = "Multi-step implementation or construction tasks.",
            Phases      = ["Plan", "Execute"],
            TriggerKeywords = ["build", "plan", "create", "design", "set up", "how to", "generate", "implement a"]
        },
        new()
        {
            Name        = "ChainOfThought",
            Description = "Breaks the problem into explicit, numbered reasoning steps shown to the user.",
            WhenToUse   = "Analytical, explanatory, or conceptual questions (default fallback).",
            Phases      = ["Step1", "Step2", "...", "FinalAnswer"],
            TriggerKeywords = ["explain", "why", "how does", "what is", "analyze", "describe"]
        }
    ];

    public Task<IReadOnlyList<PatternInfo>> HandleAsync(
        GetPatternsQuery query, CancellationToken ct)
        => Task.FromResult(Patterns);
}
