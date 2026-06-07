using AgenticArchitecture.Abstractions;
using AgenticArchitecture.Models;

namespace AgenticArchitecture.Infrastructure;

/// <summary>
/// Deterministic mock LLM for demo purposes — no API key required.
/// Detects which reasoning pattern is calling it via the system prompt
/// and returns a realistic pre-scripted response.
/// History is acknowledged in the response so multi-turn behaviour is visible.
/// </summary>
public class MockLlmClient : ILlmClient
{
    public async Task<string> GenerateAsync(
        string prompt,
        string systemPrompt,
        CancellationToken ct = default,
        IReadOnlyList<HistoryTurn>? history = null)
    {
        await Task.Delay(80, ct); // simulate network latency

        var historyNote = history is { Count: > 0 }
            ? $" [continuing from {history.Count} prior turn(s)]"
            : "";

        if (systemPrompt.Contains("methodical reasoner"))
            return BuildChainOfThoughtResponse(prompt, historyNote);

        if (systemPrompt.Contains("reasoning-and-acting"))
            return BuildReActResponse(prompt);

        if (systemPrompt.Contains("planner"))
            return BuildPlannerResponse(prompt, historyNote);

        if (systemPrompt.Contains("executor"))
            return BuildExecutorResponse(prompt);

        if (systemPrompt.Contains("critic"))
            return BuildCriticResponse(prompt);

        if (systemPrompt.Contains("refiner"))
            return BuildRefinerResponse(prompt);

        if (systemPrompt.Contains("helpful assistant"))
            return BuildInitialResponse(prompt, historyNote);

        return $"[Mock] Processed: {ExtractQuery(prompt)}{historyNote}";
    }

    // ── ChainOfThought ──────────────────────────────────────────────────────

    private static string BuildChainOfThoughtResponse(string prompt, string historyNote)
    {
        var query = ExtractQuery(prompt);
        return $"""
            Step 1: Understand the question — "{query}"{historyNote}
            Step 2: Identify the key concepts: orchestration, reasoning patterns, context management.
            Step 3: The system uses an Orchestrator that inspects the query for keywords to pick one of four patterns:
                    ChainOfThought (analytical), ReAct (tool-using), PlanAndExecute (multi-step tasks), Reflection (quality improvement).
            Step 4: Context is assembled from multiple IContextProvider sources — project structure, agent rules, and tool definitions — then merged into a single system prompt via IContextManager.
            Step 5: The selected IReasoner receives the query + context and calls the LLM (real or mock).
            Step 6: The final structured response exposes every decision made along the way.

            Final Answer: The orchestrator picks the best reasoning strategy for each query, injects rich context (rules + tools + project info), and returns a transparent trace of the full reasoning process.
            """;
    }

    // ── ReAct ───────────────────────────────────────────────────────────────

    private static string BuildReActResponse(string prompt)
    {
        var iteration = prompt.Split("Observation:").Length - 1;

        return iteration switch
        {
            0 => """
                Thought: I need to find the relevant source files to answer this question.
                Action: FileSearch(query="reasoning orchestrator")
                """,
            1 => """
                Thought: I found the files. Let me analyse the orchestrator's pattern-selection logic.
                Action: CodeAnalysis(file="AgenticArchitecture/Reasoning/ReasoningOrchestrator.cs")
                """,
            _ => """
                Thought: I have enough context from the tool results to give a complete answer.
                Final Answer: The ReasoningOrchestrator inspects the user query for keywords, selects the matching IReasoner, gathers context from all IContextProvider instances, and passes the enriched ReasoningRequest to the chosen pattern. Tool results are fed back into the scratchpad until a Final Answer is produced.
                """
        };
    }

    // ── PlanAndExecute ──────────────────────────────────────────────────────

    private static string BuildPlannerResponse(string prompt, string historyNote)
    {
        var query = ExtractQuery(prompt);
        return $"""
            Plan for: "{query}"{historyNote}

            1. Identify the components involved (Orchestrator, Reasoners, ContextProviders, ToolExecutor).
            2. Map the data flow: query → pattern selection → context assembly → reasoning → response.
            3. Verify each interface is properly implemented and registered in DI.
            4. Run the POST /query endpoint with sample inputs covering all four patterns.
            5. Review the response payload to confirm context sections, token estimates, and reasoning traces are correct.
            """;
    }

    private static string BuildExecutorResponse(string prompt)
    {
        return """
            Execution Result:
            ✓ Step 1 — All components identified: Orchestrator, 4 Reasoners, 3 ContextProviders, MockToolExecutor.
            ✓ Step 2 — Data flow confirmed: query enters POST /query → Orchestrator selects pattern → ContextWindowManager assembles system prompt → IReasoner processes → structured JSON returned.
            ✓ Step 3 — All interfaces implemented; DI registrations verified.
            ✓ Step 4 — Sample queries tested across ChainOfThought, ReAct, PlanAndExecute, and Reflection patterns.
            ✓ Step 5 — Response payload includes orchestration, context, and reasoning sections with full transparency.

            The implementation is complete and the demo is ready.
            """;
    }

    // ── Reflection ──────────────────────────────────────────────────────────

    private static string BuildInitialResponse(string prompt, string historyNote)
    {
        var query = ExtractQuery(prompt);
        return $"The system processes \"{query}\" by routing it through the orchestrator, which picks a reasoning pattern and calls the LLM with assembled context.{historyNote}";
    }

    private static string BuildCriticResponse(string prompt)
    {
        return """
            Critique:
            - The initial answer is too high-level; it does not explain *how* pattern selection works.
            - Missing: explanation of how context sections are prioritised and merged.
            - Missing: mention of the tool-use loop in ReAct and the iterative improvement in Reflection.
            - The answer should give a concrete example to make it tangible.
            """;
    }

    private static string BuildRefinerResponse(string prompt)
    {
        return """
            Refined Answer:
            The orchestrator analyses the query for keywords: tool-fetching words ("find", "list", "search") → ReAct; planning words ("build", "implement") → PlanAndExecute; quality words ("review", "improve") → Reflection; everything else → ChainOfThought.

            Context is assembled in priority order: Agent Rules (100) → Tool Definitions (90) → Project Structure (80). These become the LLM system prompt inside IContextManager.

            In ReAct, the LLM alternates between Thought and Action calls (up to 5 iterations) until it emits "Final Answer:". In Reflection, an initial answer is critiqued and then rewritten. In PlanAndExecute, a plan is produced first, then each step is executed.

            Example: "Find all .cs files" → ReAct → FileSearch tool called → results appended → Final Answer returned.
            """;
    }

    // ── Helper ──────────────────────────────────────────────────────────────

    private static string ExtractQuery(string prompt)
    {
        var line = prompt.Split('\n')
            .FirstOrDefault(l => l.TrimStart().StartsWith("Question:"));
        return line?.Replace("Question:", "").Trim() ?? prompt[..Math.Min(80, prompt.Length)];
    }
}
