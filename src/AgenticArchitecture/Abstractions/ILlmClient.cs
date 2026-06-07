using AgenticArchitecture.Models;

namespace AgenticArchitecture.Abstractions;

public interface ILlmClient
{
    /// <param name="prompt">The current user prompt.</param>
    /// <param name="systemPrompt">The system / context prompt.</param>
    /// <param name="ct">Cancellation token.</param>
    /// <param name="history">
    /// Prior conversation turns (oldest-first) for multi-turn sessions.
    /// Pass null or empty for single-turn calls.
    /// </param>
    Task<string> GenerateAsync(
        string prompt,
        string systemPrompt,
        CancellationToken ct = default,
        IReadOnlyList<HistoryTurn>? history = null);
}
