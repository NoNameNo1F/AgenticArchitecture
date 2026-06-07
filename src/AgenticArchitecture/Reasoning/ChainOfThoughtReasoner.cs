using AgenticArchitecture.Abstractions;
using AgenticArchitecture.Models;
using Microsoft.Extensions.Logging;

namespace AgenticArchitecture.Reasoning;

public class ChainOfThoughtReasoner : BaseReasoner
{
    public override ReasoningPattern Pattern => ReasoningPattern.ChainOfThought;

    public ChainOfThoughtReasoner(ILlmClient llmClient, ILogger<ChainOfThoughtReasoner> logger)
        : base(llmClient, logger) { }

    protected override async Task<string> ExecuteReasoningAsync(ReasoningRequest request, CancellationToken ct)
    {
        var prompt = $"""
            Solve this step by step:

            {(request.AdditionalContext != null ? $"Context:\n{request.AdditionalContext}\n\n" : "")}
            Question: {request.Query}
            """;

        ReasoningProgressContext.Emit(new ReasoningStep("phase", "Generating step-by-step reasoning..."));

        var answer = await AskLlmAsync(prompt,
            "You are a methodical reasoner. Show every step explicitly.", ct,
            request.History.Count > 0 ? request.History : null);

        ReasoningProgressContext.Emit(new ReasoningStep("thought", answer));
        ReasoningProgressContext.Emit(new ReasoningStep("final_answer", answer));
        return answer;
    }
}
