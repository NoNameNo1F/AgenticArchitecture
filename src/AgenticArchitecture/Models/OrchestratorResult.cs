namespace AgenticArchitecture.Models;

public record OrchestratorResult
{
    public string Query { get; init; } = "";
    public ReasoningPattern SelectedPattern { get; init; }
    public string SelectionReason { get; init; } = "";
    public List<ContextSection> ContextSections { get; init; } = [];
    public string SystemPrompt { get; init; } = "";
    public int EstimatedTokens { get; init; }
    public ReasoningResult ReasoningResult { get; init; } = new();
}
