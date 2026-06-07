using System.Text;
using System.Text.RegularExpressions;
using AgenticArchitecture.Abstractions;
using AgenticArchitecture.Models;
using Microsoft.Extensions.Logging;

namespace AgenticArchitecture.Reasoning;

public class ReActReasoner : BaseReasoner
{
    private readonly IToolExecutor _toolExecutor;
    private const int MaxIterations = 5;

    public override ReasoningPattern Pattern => ReasoningPattern.ReAct;

    public ReActReasoner(
        ILlmClient llmClient,
        IToolExecutor toolExecutor,
        ILogger<ReActReasoner> logger) : base(llmClient, logger)
    {
        _toolExecutor = toolExecutor;
    }

    protected override async Task<string> ExecuteReasoningAsync(ReasoningRequest request, CancellationToken ct)
    {
        var scratchpad = new StringBuilder();
        scratchpad.AppendLine($"Question: {request.Query}\n");

        if (request.AdditionalContext != null)
            scratchpad.AppendLine($"Context available: yes\n");

        // History is injected only on the first iteration to seed the LLM with conversation context.
        var historyForFirstCall = request.History.Count > 0 ? request.History : null;

        // Build a system prompt that includes the live tool catalogue so the LLM knows
        // exactly what tools exist, what they do, and what parameters they accept.
        var toolCatalogue = _toolExecutor.GetToolDescriptions();
        var systemPrompt  = BuildSystemPrompt(toolCatalogue);

        for (int i = 0; i < MaxIterations; i++)
        {
            Logger.LogInformation("ReAct iteration {Iteration}/{Max}", i + 1, MaxIterations);

            var thought = await AskLlmAsync(scratchpad.ToString(), systemPrompt, ct,
                i == 0 ? historyForFirstCall : null);

            // Emit the raw thought from the LLM
            ReasoningProgressContext.Emit(new ReasoningStep("thought", thought, Iteration: i + 1));

            // Check for Final Answer first
            var finalAnswerMatch = Regex.Match(thought, @"Final Answer:\s*(.+)", RegexOptions.Singleline);
            if (finalAnswerMatch.Success)
            {
                var answer = finalAnswerMatch.Groups[1].Value.Trim();
                ReasoningProgressContext.Emit(new ReasoningStep("final_answer", answer, Iteration: i + 1));
                return answer;
            }

            // Check for Action — tool names can be "serverName.toolName"
            var actionMatch = Regex.Match(thought, @"Action:\s*([\w.]+)\(([^)]*)\)");
            if (!actionMatch.Success)
            {
                ReasoningProgressContext.Emit(new ReasoningStep("final_answer", thought, Iteration: i + 1));
                return thought; // LLM gave a plain response — treat as final answer
            }

            var toolName = actionMatch.Groups[1].Value;
            var args = ParseArgs(actionMatch.Groups[2].Value);
            var argsStrings = args.ToDictionary(kv => kv.Key, kv => kv.Value?.ToString() ?? "");

            ReasoningProgressContext.Emit(new ReasoningStep(
                "tool_call", $"{toolName}({actionMatch.Groups[2].Value})",
                ToolName: toolName, ToolArgs: argsStrings, Iteration: i + 1));

            Logger.LogInformation("Calling tool: {Tool}", toolName);
            var observation = await _toolExecutor.ExecuteAsync(toolName, args, ct);

            ReasoningProgressContext.Emit(new ReasoningStep("observation", observation, ToolName: toolName, Iteration: i + 1));

            scratchpad.AppendLine(thought);
            scratchpad.AppendLine($"Observation: {observation}\n");
        }

        var maxIterMsg = "Max iterations reached without a final answer.";
        ReasoningProgressContext.Emit(new ReasoningStep("final_answer", maxIterMsg));
        return maxIterMsg;
    }

    protected override Task<Dictionary<string, object>> GetMetadataAsync(ReasoningRequest request)
        => Task.FromResult(new Dictionary<string, object>
        {
            ["maxIterations"] = MaxIterations,
            ["toolsAvailable"] = _toolExecutor.GetToolDescriptions()
        });

    private static Dictionary<string, object> ParseArgs(string raw)
    {
        var args = new Dictionary<string, object>();
        foreach (var part in raw.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            var kv = part.Split('=', 2);
            if (kv.Length == 2)
                args[kv[0].Trim()] = kv[1].Trim().Trim('"');
        }
        return args;
    }

    private static string BuildSystemPrompt(string toolCatalogue) =>
        $"""
        You are a reasoning-and-acting agent. Think step-by-step, then act.

        RESPONSE FORMAT — always use exactly one of these:
          Thought: <your reasoning>
          Action: serverName.toolName(key="value", key2="value2")
        — OR —
          Final Answer: <your complete answer>

        AVAILABLE TOOLS:
        {toolCatalogue}

        RULES:
        - Tool name format is always serverName.toolName (e.g. filesystem.read_file)
        - Only call tools that appear in the AVAILABLE TOOLS list above
        - When you have enough information, output Final Answer immediately
        - Do not fabricate tool names or arguments not listed in the tool schema
        """;
}
