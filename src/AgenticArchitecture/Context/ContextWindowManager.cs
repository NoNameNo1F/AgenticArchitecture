using System.Text;
using AgenticArchitecture.Abstractions;
using AgenticArchitecture.Models;

namespace AgenticArchitecture.Context;

public class ContextWindowManager : IContextManager
{
    private readonly List<ContextSection> _sections = [];
    // Rough estimate: 1 token ≈ 4 characters
    private const int CharsPerToken = 4;

    public void AddSection(ContextSection section)
    {
        _sections.RemoveAll(s => s.Type == section.Type); // replace if same type
        _sections.Add(section);
        _sections.Sort((a, b) => b.Priority.CompareTo(a.Priority)); // highest priority first
    }

    public ConversationPayload BuildPayload(IEnumerable<ContextMessage> history)
    {
        var sb = new StringBuilder();
        sb.AppendLine("You are an intelligent agent with access to context, rules, and tools.\n");

        foreach (var section in _sections)
        {
            sb.AppendLine($"## {section.Label}");
            sb.AppendLine(section.Content);
            sb.AppendLine();
        }

        var systemPrompt = sb.ToString();
        var messages = history.ToList();
        var estimatedTokens = systemPrompt.Length / CharsPerToken
            + messages.Sum(m => m.Content.Length / CharsPerToken);

        return new ConversationPayload
        {
            SystemPrompt = systemPrompt,
            Messages = messages,
            EstimatedTokens = estimatedTokens
        };
    }
}
