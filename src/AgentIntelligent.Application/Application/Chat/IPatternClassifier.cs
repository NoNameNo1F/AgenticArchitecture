using AgentIntelligent.Domain.Aggregates;

namespace AgentIntelligent.Application.Chat;

/// <summary>
/// Classifies the reasoning pattern to use for a given query before the main agent turn.
/// Falls back to <c>ReAct</c> on timeout or error.
/// </summary>
public interface IPatternClassifier
{
    /// <summary>
    /// Returns the pattern name (ChainOfThought | ReAct | PlanAndExecute | Reflection).
    /// Effort controls which patterns are allowed:
    ///   Low      → always ChainOfThought
    ///   Balanced → LLM chooses freely
    ///   High     → PlanAndExecute or Reflection preferred
    /// </summary>
    Task<string> ClassifyPatternAsync(
        string query,
        string context,
        Effort effort,
        CancellationToken ct = default);
}
