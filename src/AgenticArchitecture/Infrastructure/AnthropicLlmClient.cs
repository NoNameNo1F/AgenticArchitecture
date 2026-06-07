using AgenticArchitecture.Abstractions;
using AgenticArchitecture.Models;
using Anthropic.SDK;
using Anthropic.SDK.Messaging;
using ContentType = Anthropic.SDK.Messaging.ContentType;

namespace AgenticArchitecture.Infrastructure;

public class AnthropicLlmClient : ILlmClient
{
    private readonly AnthropicClient _client;
    private readonly string _model;

    public AnthropicLlmClient(string apiKey, string model = "claude-sonnet-4-20250514")
    {
        _client = new AnthropicClient(apiKey);
        _model  = NormalizeModelId(model);
    }

    /// <summary>
    /// Accepts shorthand like "sonnet-4.6" or "sonnet-4-6" and expands to the
    /// full Anthropic model ID "claude-sonnet-4-6".
    /// </summary>
    private static string NormalizeModelId(string model)
    {
        var normalized = model.Trim().Replace('.', '-');
        return normalized.StartsWith("claude-", StringComparison.OrdinalIgnoreCase)
            ? normalized
            : $"claude-{normalized}";
    }

    public async Task<string> GenerateAsync(
        string prompt,
        string systemPrompt,
        CancellationToken ct = default,
        IReadOnlyList<HistoryTurn>? history = null)
    {
        var messages = new List<Message>();

        // Inject prior turns so Claude has full conversation context
        if (history is { Count: > 0 })
        {
            foreach (var turn in history)
            {
                messages.Add(new Message(
                    turn.Role == "user" ? RoleType.User : RoleType.Assistant,
                    turn.Content));
            }
        }

        // Current prompt as the latest user message
        messages.Add(new Message(RoleType.User, prompt));

        var response = await _client.Messages.GetClaudeMessageAsync(new()
        {
            Model     = _model,
            MaxTokens = 4096,
            System    = [new(systemPrompt) { Text = systemPrompt }],
            Messages  = messages
        }, ct);

        return response.Content
            .Where(c => c.Type == ContentType.text)
            .Cast<TextContent>()
            .Select(c => c.Text)
            .Aggregate("", (a, b) => a + b);
    }
}
