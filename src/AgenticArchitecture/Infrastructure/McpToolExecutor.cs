using AgenticArchitecture.Abstractions;

namespace AgenticArchitecture.Infrastructure;

/// <summary>
/// Placeholder for a real MCP-backed tool executor.
/// Requires ModelContextProtocol packages targeting .NET 10+.
/// Use MockToolExecutor for the demo, or swap this in when running on .NET 10.
/// </summary>
public class McpToolExecutor : IToolExecutor
{
    public Task<string> ExecuteAsync(string toolName, Dictionary<string, object> arguments, CancellationToken ct = default)
        => Task.FromResult($"[MCP] Tool '{toolName}' called — wire up a real MCP server to enable this.");

    public string GetToolDescriptions()
        => "MCP tools: [connect an MCP server to load tool definitions dynamically]";
}
