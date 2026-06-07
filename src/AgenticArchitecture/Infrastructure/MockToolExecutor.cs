using AgenticArchitecture.Abstractions;

namespace AgenticArchitecture.Infrastructure;

/// <summary>
/// Demo tool executor with three simulated tools: FileSearch, CodeAnalysis, DBQuery.
/// Swap with McpToolExecutor when a real MCP server is available.
/// </summary>
public class MockToolExecutor : IToolExecutor
{
    private static readonly Dictionary<string, Func<Dictionary<string, object>, string>> Tools = new()
    {
        ["FileSearch"] = args =>
        {
            var query = ArgString(args, "query", "files");
            return $"""
                FileSearch results for "{query}":
                  AgenticArchitecture/Reasoning/ReasoningOrchestrator.cs
                  AgenticArchitecture/Reasoning/ChainOfThoughtReasoner.cs
                  AgenticArchitecture/Reasoning/ReActReasoner.cs
                  AgenticArchitecture/Reasoning/PlanAndExecuteReasoner.cs
                  AgenticArchitecture/Reasoning/ReflectionReasoner.cs
                  AgenticArchitecture/Context/ContextWindowManager.cs
                  AgenticArchitecture/Context/RulesContextProvider.cs
                  AgentIntelligent/Program.cs
                """;
        },

        ["CodeAnalysis"] = args =>
        {
            var file = ArgString(args, "file", "unknown");
            return $"""
                CodeAnalysis of "{file}":
                  Pattern: Implements interface-based design (IReasoner / IContextProvider)
                  Complexity: Low-Medium (clean single-responsibility)
                  Dependencies: ILlmClient, ILogger (injected via DI)
                  Notes: Follows Template Method pattern; extensible via BaseReasoner.
                """;
        },

        // $$""" lets single { and } be literal content; {{sql}} is the interpolation hole
        ["DBQuery"] = args =>
        {
            var sql = ArgString(args, "sql", "SELECT *");
            return $$"""
                DBQuery result for "{{sql}}":
                  Row 1: { id: 1, pattern: "ChainOfThought", use_case: "analytical questions" }
                  Row 2: { id: 2, pattern: "ReAct",          use_case: "tool-requiring queries" }
                  Row 3: { id: 3, pattern: "PlanAndExecute", use_case: "multi-step tasks"       }
                  Row 4: { id: 4, pattern: "Reflection",     use_case: "review & improvement"   }
                """;
        }
    };

    public Task<string> ExecuteAsync(string toolName, Dictionary<string, object> arguments, CancellationToken ct = default)
    {
        if (Tools.TryGetValue(toolName, out var handler))
            return Task.FromResult(handler(arguments));

        return Task.FromResult(
            $"Tool '{toolName}' not found. Available: {string.Join(", ", Tools.Keys)}");
    }

    public string GetToolDescriptions() => """
        Available Tools:
          FileSearch(query: string)   — Search project files by name or content keyword
          CodeAnalysis(file: string)  — Analyse code structure and quality of a specific file
          DBQuery(sql: string)        — Execute a read-only SQL query against the project database
        """;

    private static string ArgString(Dictionary<string, object> args, string key, string fallback)
        => args.TryGetValue(key, out var v) ? v?.ToString() ?? fallback : fallback;
}
