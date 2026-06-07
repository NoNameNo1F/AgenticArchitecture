using System.ClientModel;
using AgenticArchitecture.Abstractions;
using AgenticArchitecture.Models;
using OpenAI;
using OpenAI.Chat;

namespace AgentIntelligent.Infrastructure.Llm;

/// <summary>
/// ILlmClient implementation for OpenAI-compatible APIs.
/// Works for both OpenAI (https://api.openai.com/v1) and
/// Zhipu AI (https://open.bigmodel.cn/api/paas/v4) — both are OpenAI-compatible.
/// </summary>
public sealed class OpenAiLlmClient : ILlmClient
{
    private readonly ChatClient _chatClient;

    public OpenAiLlmClient(string apiKey, string model, string? baseUrl = null)
    {
        var options = baseUrl is not null
            ? new OpenAIClientOptions { Endpoint = new Uri(baseUrl) }
            : new OpenAIClientOptions();

        var openAiClient = new OpenAIClient(new ApiKeyCredential(apiKey), options);
        _chatClient = openAiClient.GetChatClient(model);
    }

    public async Task<string> GenerateAsync(
        string prompt,
        string systemPrompt,
        CancellationToken ct = default,
        IReadOnlyList<HistoryTurn>? history = null)
    {
        var messages = new List<ChatMessage>();

        if (!string.IsNullOrWhiteSpace(systemPrompt))
            messages.Add(new SystemChatMessage(systemPrompt));

        if (history is { Count: > 0 })
        {
            foreach (var turn in history)
            {
                messages.Add(turn.Role == "user"
                    ? new UserChatMessage(turn.Content)
                    : new AssistantChatMessage(turn.Content));
            }
        }

        messages.Add(new UserChatMessage(prompt));

        var completion = await _chatClient.CompleteChatAsync(messages, cancellationToken: ct);
        return completion.Value.Content[0].Text;
    }
}
