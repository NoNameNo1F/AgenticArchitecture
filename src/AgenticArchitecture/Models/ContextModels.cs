namespace AgenticArchitecture.Models;

public enum ContextSectionType
{
    ProjectStructure,
    CodeIndex,
    GitStatus,
    OpenFiles,
    ToolDefinitions,
    ReasoningInstructions
}

public record ContextSection
{
    public string Label { get; init; } = "";
    public string Content { get; init; } = "";
    public int Priority { get; init; }
    public ContextSectionType Type { get; init; }
}

public record ContextMessage
{
    public string Role { get;  init; } = "";
    public string Content { get; init; } = "";
    public DateTime Timestamp { get; init; }
}

public record ConversationPayload
{
    public string SystemPrompt { get; init; } = "";
    public List<ContextMessage> Messages { get; init; } = [];
    public int EstimatedTokens { get; init; }
}