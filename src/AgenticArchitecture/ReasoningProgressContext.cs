using System.Threading.Channels;
using AgenticArchitecture.Models;

namespace AgenticArchitecture;

/// <summary>
/// Ambient progress channel for the current reasoning pass.
///
/// The SSE endpoint calls <see cref="Use"/> before invoking the orchestrator,
/// which makes the <see cref="ChannelWriter{T}"/> available to all reasoners
/// through the async call chain via <c>AsyncLocal&lt;T&gt;</c>.
///
/// Reasoners call <see cref="Emit"/> to publish steps — it is a no-op
/// when no streaming consumer is registered (normal HTTP path).
/// </summary>
public static class ReasoningProgressContext
{
    private static readonly AsyncLocal<ChannelWriter<ReasoningStep>?> _writer = new();

    /// <summary>The active writer, or <c>null</c> if not in a streaming call.</summary>
    public static ChannelWriter<ReasoningStep>? Current => _writer.Value;

    /// <summary>Emit a step to the current streaming consumer (no-op if none).</summary>
    public static void Emit(ReasoningStep step) => _writer.Value?.TryWrite(step);

    /// <summary>
    /// Registers a <see cref="ChannelWriter{T}"/> for the duration of the returned scope.
    /// Dispose the returned handle to clear the context.
    /// </summary>
    public static IDisposable Use(ChannelWriter<ReasoningStep> writer)
    {
        _writer.Value = writer;
        return new Scope();
    }

    private sealed class Scope : IDisposable
    {
        public void Dispose() => _writer.Value = null;
    }
}
