using AgenticArchitecture.Abstractions;
using AgenticArchitecture.Models;

namespace AgenticArchitecture.Context;

public class RulesContextProvider : IContextProvider
{
    public int Priority => 100; // highest — always first in system prompt
    public ContextSectionType Type => ContextSectionType.ReasoningInstructions;

    public Task<ContextSection> GatherAsync(CancellationToken ct = default)
    {
        const string rules = """
            AGENT RULES & CONSTRAINTS:
            1. Think step-by-step before answering; never skip reasoning.
            2. Use available tools when you need external information — do not guess.
            3. Cite evidence or tool results for each conclusion you draw.
            4. If uncertain, state what additional information is needed.
            5. Break complex tasks into smaller sub-tasks before executing.
            6. Validate assumptions before acting on them.
            7. Prefer factual, verifiable statements over speculation.
            8. Always produce a clear, concise Final Answer after reasoning.
            """;

        return Task.FromResult(new ContextSection
        {
            Label = "Agent Rules",
            Content = rules,
            Priority = Priority,
            Type = Type
        });
    }
}
