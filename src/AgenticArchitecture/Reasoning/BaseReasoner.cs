using AgenticArchitecture.Abstractions;
using AgenticArchitecture.Models;
using Microsoft.Extensions.Logging;

namespace AgenticArchitecture.Reasoning;

public abstract class BaseReasoner : IReasoner
{
    protected readonly ILlmClient LlmClient;
    protected readonly ILogger Logger;

    protected BaseReasoner(ILlmClient llmClient, ILogger logger)
    {
        LlmClient = llmClient;
        Logger = logger;
    }

    public abstract ReasoningPattern Pattern { get; }

    public async Task<ReasoningResult> ReasonAsync(ReasoningRequest request, CancellationToken ct = default)
    {
        Logger.LogInformation("Starting {Pattern} reasoning for query: {Query}", Pattern, request.Query);

        try
        {
            var result = await ExecuteReasoningAsync(request, ct);

            return new ReasoningResult
            {
                FinalAnswer = result,
                Pattern = Pattern,
                Success = true,
                Metadata = await GetMetadataAsync(request)
            };
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "{Pattern} reasoning failed", Pattern);
            return new ReasoningResult
            {
                FinalAnswer = $"Error during {Pattern}: {ex.Message}",
                Pattern = Pattern,
                Success = false
            };
        }
    }

    protected abstract Task<string> ExecuteReasoningAsync(ReasoningRequest request, CancellationToken ct);

    protected virtual Task<Dictionary<string, object>> GetMetadataAsync(ReasoningRequest request)
        => Task.FromResult(new Dictionary<string, object>());

    protected async Task<string> AskLlmAsync(
        string prompt,
        string systemPrompt,
        CancellationToken ct,
        IReadOnlyList<HistoryTurn>? history = null)
        => await LlmClient.GenerateAsync(prompt, systemPrompt, ct, history);
}
