using AgenticArchitecture.Abstractions;
using AgenticArchitecture.Models;
using Microsoft.Extensions.Logging;

namespace AgenticArchitecture.Reasoning;

/// <summary>
/// Three-phase loop:
///   1. Actor   — produces an initial answer.
///   2. Critic  — identifies gaps, errors, or missing depth.
///   3. Refiner — rewrites the answer addressing the critique.
/// </summary>
public class ReflectionReasoner : BaseReasoner
{
    public override ReasoningPattern Pattern => ReasoningPattern.Reflection;

    public ReflectionReasoner(ILlmClient llmClient, ILogger<ReflectionReasoner> logger)
        : base(llmClient, logger) { }

    protected override async Task<string> ExecuteReasoningAsync(ReasoningRequest request, CancellationToken ct)
    {
        // ── Phase 1: Initial answer ────────────────────────────────────────
        Logger.LogInformation("Reflection — generating initial answer");
        ReasoningProgressContext.Emit(new ReasoningStep("phase", "Phase 1: Initial Answer"));

        var initialPrompt = $"""
            {(request.AdditionalContext != null ? $"Context:\n{request.AdditionalContext}\n\n" : "")}
            Answer the following question:
            {request.Query}
            """;

        var initialAnswer = await AskLlmAsync(initialPrompt,
            "You are a helpful assistant. Provide an initial answer.", ct,
            request.History.Count > 0 ? request.History : null);

        ReasoningProgressContext.Emit(new ReasoningStep("thought", initialAnswer));

        // ── Phase 2: Critique ──────────────────────────────────────────────
        Logger.LogInformation("Reflection — critiquing initial answer");
        ReasoningProgressContext.Emit(new ReasoningStep("phase", "Phase 2: Self-Critique"));

        var critiquePrompt = $"""
            Question: {request.Query}

            Initial answer:
            {initialAnswer}

            Critique the answer above. What is missing, inaccurate, or too vague?
            Be specific and constructive.
            """;

        var critique = await AskLlmAsync(critiquePrompt,
            "You are a rigorous critic. Identify every weakness in the answer.", ct);

        ReasoningProgressContext.Emit(new ReasoningStep("observation", critique));

        // ── Phase 3: Refined answer ────────────────────────────────────────
        Logger.LogInformation("Reflection — refining answer");
        ReasoningProgressContext.Emit(new ReasoningStep("phase", "Phase 3: Refined Answer"));

        var refinePrompt = $"""
            Original question: {request.Query}

            Initial answer:
            {initialAnswer}

            Critique:
            {critique}

            Now write an improved, comprehensive answer that addresses every point in the critique.
            """;

        var refinedAnswer = await AskLlmAsync(refinePrompt,
            "You are a skilled refiner. Produce a clearly improved answer.", ct);

        ReasoningProgressContext.Emit(new ReasoningStep("final_answer", refinedAnswer));

        return $"""
            ── INITIAL ANSWER ────────────────────────────────────────────────
            {initialAnswer}

            ── CRITIQUE ──────────────────────────────────────────────────────
            {critique}

            ── REFINED ANSWER ────────────────────────────────────────────────
            {refinedAnswer}
            """;
    }

    protected override Task<Dictionary<string, object>> GetMetadataAsync(ReasoningRequest request)
        => Task.FromResult(new Dictionary<string, object>
        {
            ["phases"] = new[] { "InitialAnswer", "Critique", "RefinedAnswer" },
            ["description"] = "Iterative self-improvement: generate → critique → refine"
        });
}
