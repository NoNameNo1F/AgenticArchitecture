using AgentIntelligent.Application.Interfaces;
using AgentIntelligent.Domain.Aggregates;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace AgentIntelligent.Application.Chat;

/// <summary>
/// Calls the LLM with a configurable classifier prompt to choose a reasoning pattern.
/// Times out after 5 seconds and falls back to <c>ReAct</c>.
/// </summary>
public sealed class PatternClassifier : IPatternClassifier
{
    private static readonly string[] ValidPatterns =
        ["ChainOfThought", "ReAct", "PlanAndExecute", "Reflection"];

    private const string DefaultFallback = "ReAct";
    private const int TimeoutMs = 5_000;

    private readonly IReasoningOrchestrator _orchestrator;
    private readonly IConfiguration _configuration;
    private readonly ILogger<PatternClassifier> _logger;

    public PatternClassifier(
        IReasoningOrchestrator orchestrator,
        IConfiguration configuration,
        ILogger<PatternClassifier> logger)
    {
        _orchestrator   = orchestrator;
        _configuration  = configuration;
        _logger         = logger;
    }

    public async Task<string> ClassifyPatternAsync(
        string query,
        string context,
        Effort effort,
        CancellationToken ct = default)
    {
        // Low effort always uses ChainOfThought (no LLM call needed)
        if (effort == Effort.Low) return "ChainOfThought";

        var prompt = BuildPrompt(query, context, effort);

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(TimeoutMs);

        try
        {
            var response = await _orchestrator.ProcessAsync(prompt, cts.Token);
            var pattern  = ExtractPattern(response.FinalAnswer);
            _logger.LogInformation("PatternClassifier: selected {Pattern} for query", pattern);
            return pattern;
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("PatternClassifier: timed out, falling back to {Fallback}", DefaultFallback);
            return DefaultFallback;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "PatternClassifier: error, falling back to {Fallback}", DefaultFallback);
            return DefaultFallback;
        }
    }

    private string BuildPrompt(string query, string context, Effort effort)
    {
        var template = _configuration["Agent:PatternSelectionPrompt"]
            ?? "Given the query: '{query}' and context: '{context}', respond with exactly one of: ChainOfThought, ReAct, PlanAndExecute, Reflection.";

        var effortHint = effort switch
        {
            Effort.High => "Effort level is High — prefer a deep reasoning pattern such as PlanAndExecute or Reflection.",
            _           => $"Effort level is {effort}."
        };

        return $"{effortHint}\n\n" + template
            .Replace("{query}", query)
            .Replace("{context}", context);
    }

    private static string ExtractPattern(string llmResponse)
    {
        foreach (var pattern in ValidPatterns)
        {
            if (llmResponse.Contains(pattern, StringComparison.OrdinalIgnoreCase))
                return pattern;
        }
        return DefaultFallback;
    }
}
