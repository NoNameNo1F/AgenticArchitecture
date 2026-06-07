using AgenticArchitecture.Models;

namespace AgenticArchitecture.Abstractions;

public interface IReasoner
{
    ReasoningPattern Pattern { get; }
    Task<ReasoningResult> ReasonAsync(ReasoningRequest request, CancellationToken ct = default);
}