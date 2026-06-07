using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using AgenticArchitecture.Abstractions;
using AgenticArchitecture.Models;

namespace AgentIntelligent.Infrastructure.Llm;

/// <summary>
/// ILlmClient implementation for locally-hosted Ollama models.
/// Uses the OpenAI-compatible REST endpoint: POST {baseUrl}/v1/chat/completions
/// No extra NuGet package required — uses System.Net.Http.Json from the SDK.
/// </summary>
public sealed class OllamaLlmClient : ILlmClient
{
    private static readonly HttpClient _http = new();

    private readonly string _baseUrl;
    private readonly string _model;

    public OllamaLlmClient(string baseUrl, string model)
    {
        _baseUrl = baseUrl.TrimEnd('/');
        _model   = model;
    }

    public async Task<string> GenerateAsync(
        string prompt,
        string systemPrompt,
        CancellationToken ct = default,
        IReadOnlyList<HistoryTurn>? history = null)
    {
        var messages = new List<OllamaChatMessage>();

        if (!string.IsNullOrWhiteSpace(systemPrompt))
            messages.Add(new OllamaChatMessage("system", systemPrompt));

        if (history is { Count: > 0 })
        {
            foreach (var turn in history)
                messages.Add(new OllamaChatMessage(turn.Role, turn.Content));
        }

        messages.Add(new OllamaChatMessage("user", prompt));

        var request = new OllamaChatRequest(_model, messages);

        var response = await _http.PostAsJsonAsync(
            $"{_baseUrl}/v1/chat/completions", request, ct);

        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<OllamaChatResponse>(
            cancellationToken: ct);

        return result?.Choices?.FirstOrDefault()?.Message?.Content
            ?? throw new InvalidOperationException("Ollama returned an empty response.");
    }

    // ── Request / Response DTOs ────────────────────────────────────────────

    private sealed record OllamaChatRequest(
        [property: JsonPropertyName("model")]    string Model,
        [property: JsonPropertyName("messages")] List<OllamaChatMessage> Messages)
    {
        [JsonPropertyName("stream")]
        public bool Stream => false;
    }

    private sealed record OllamaChatMessage(
        [property: JsonPropertyName("role")]    string Role,
        [property: JsonPropertyName("content")] string Content);

    private sealed record OllamaChatResponse(
        [property: JsonPropertyName("choices")] List<OllamaChoice>? Choices);

    private sealed record OllamaChoice(
        [property: JsonPropertyName("message")] OllamaChatMessage? Message);
}
