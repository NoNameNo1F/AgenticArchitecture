using AgenticArchitecture.Abstractions;
using AgenticArchitecture.Models;
using Microsoft.Extensions.Logging;

namespace AgenticArchitecture.Reasoning;

/// <summary>
/// Phase 1 — Planner LLM call produces a numbered plan.
/// Phase 2 — Executor LLM call synthesises the final answer from that plan.
/// </summary>
public class PlanAndExecuteReasoner : BaseReasoner
{
    public override ReasoningPattern Pattern => ReasoningPattern.PlanAndExecute;

    public PlanAndExecuteReasoner(ILlmClient llmClient, ILogger<PlanAndExecuteReasoner> logger)
        : base(llmClient, logger) { }

    protected override async Task<string> ExecuteReasoningAsync(ReasoningRequest request, CancellationToken ct)
    {
        // ── Phase 1: Plan ──────────────────────────────────────────────────
        Logger.LogInformation("PlanAndExecute — generating plan");
        ReasoningProgressContext.Emit(new ReasoningStep("phase", "Phase 1: Planning"));

        var planPrompt = $"""
            Create a numbered execution plan for the following task.
            Be concrete and specific about each step.

            {(request.AdditionalContext != null ? $"Context:\n{request.AdditionalContext}\n\n" : "")}
            Task: {request.Query}
            """;

        var plan = await AskLlmAsync(planPrompt,
            "You are a strategic planner. Produce a clear numbered plan — no prose, only steps.", ct,
            request.History.Count > 0 ? request.History : null);

        ReasoningProgressContext.Emit(new ReasoningStep("thought", plan));

        // ── Phase 2: Execute ───────────────────────────────────────────────
        Logger.LogInformation("PlanAndExecute — executing plan");
        ReasoningProgressContext.Emit(new ReasoningStep("phase", "Phase 2: Executing plan"));

        var executePrompt = $"""
            You are given a plan. Carry out each step and produce a final synthesised answer.

            Original task: {request.Query}

            Plan:
            {plan}
            """;

        var execution = await AskLlmAsync(executePrompt,
            "You are a precise executor. Follow the plan and deliver the final result.", ct);

        ReasoningProgressContext.Emit(new ReasoningStep("final_answer", execution));

        return $"""
            ── PLAN ──────────────────────────────────────────────────────────
            {plan}

            ── EXECUTION RESULT ──────────────────────────────────────────────
            {execution}
            """;
    }

    protected override Task<Dictionary<string, object>> GetMetadataAsync(ReasoningRequest request)
        => Task.FromResult(new Dictionary<string, object>
        {
            ["phases"] = new[] { "Plan", "Execute" },
            ["description"] = "Splits the task into planning and execution phases for better control"
        });
}
