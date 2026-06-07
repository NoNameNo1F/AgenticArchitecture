using AgenticArchitecture.Models;

namespace AgenticArchitecture.Abstractions;

public interface IContextProvider
{
    int Priority { get; }
    ContextSectionType Type { get; }
    Task<ContextSection> GatherAsync(CancellationToken ct = default);
}