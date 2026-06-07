namespace AgentIntelligent.Application.Commands.ProcessQuery;

/// <summary>DTO returned to the caller after the full agentic pipeline completes.</summary>
public sealed record ProcessQueryResult
{
    public Guid SessionId { get; init; }
    public string Query { get; init; } = "";
    public string Status { get; init; } = "";
    public OrchestrationDto Orchestration { get; init; } = new();
    public ContextDto Context { get; init; } = new();
    public ReasoningDto Reasoning { get; init; } = new();
    public DateTime CreatedAt { get; init; }
    public DateTime? CompletedAt { get; init; }
}

public sealed record OrchestrationDto
{
    public string SelectedPattern { get; init; } = "";
    public string SelectionReason { get; init; } = "";
    public string PatternDescription { get; init; } = "";
    public IReadOnlyList<string> AllPatterns { get; init; } = [];
}

public sealed record ContextDto
{
    public IReadOnlyList<ContextSectionDto> Sections { get; init; } = [];
    public int EstimatedTokens { get; init; }
    public string SystemPromptPreview { get; init; } = "";
}

public sealed record ContextSectionDto
{
    public string Label { get; init; } = "";
    public string Type { get; init; } = "";
    public int Priority { get; init; }
    public string ContentPreview { get; init; } = "";
}

public sealed record ReasoningDto
{
    public string Pattern { get; init; } = "";
    public string Answer { get; init; } = "";
    public bool Success { get; init; }
    public Dictionary<string, object> Metadata { get; init; } = new();
}
