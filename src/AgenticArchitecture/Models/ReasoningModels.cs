namespace AgenticArchitecture.Models;

public enum ReasoningPattern
{
    ChainOfThought,
    ReAct,
    PlanAndExecute,
    Reflection
}

public record ReasoningResult
{
    public string FinalAnswer { get; init; } = "";
    public ReasoningPattern Pattern { get; init; }
    public bool Success { get; init; }
    public Dictionary<string, object> Metadata { get; init; } = new();
}

/// <summary>
/// Input to a reasoning pass.
/// History contains the prior conversation turns (user + assistant)
/// so the LLM has full context for multi-turn sessions.
/// </summary>
public record ReasoningRequest
{
    public string Query { get; init; } = "";
    public string? AdditionalContext { get; init; }

    /// <summary>
    /// Prior conversation turns ordered oldest-first.
    /// Empty for the first turn of a session.
    /// </summary>
    public IReadOnlyList<HistoryTurn> History { get; init; } = [];
}

/// <summary>
/// A single prior turn passed to the LLM as conversation context.
/// Deliberately separate from the Domain value object so the core
/// AgenticArchitecture library has no dependency on the Domain layer.
/// </summary>
public record HistoryTurn(string Role, string Content);

/// <summary>
/// A single observable step emitted during agentic reasoning.
/// Streamed to clients via the SSE endpoint as the pipeline executes.
///
/// Type values:
///   pattern_selected — orchestrator chose a reasoning pattern
///   thought          — LLM's reasoning text (ReAct loop)
///   action           — parsed tool invocation string
///   tool_call        — structured tool name + args before execution
///   observation      — tool execution result
///   phase            — named phase boundary (PlanAndExecute / Reflection)
///   final_answer     — the completed answer
///   error            — unhandled exception during reasoning
/// </summary>
public sealed record ReasoningStep(
    string Type,
    string Content,
    string? ToolName = null,
    Dictionary<string, string>? ToolArgs = null,
    int? Iteration = null)
{
    public DateTime Timestamp { get; } = DateTime.UtcNow;
}
