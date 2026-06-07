using AgenticArchitecture.Abstractions;

namespace AgenticArchitecture.Infrastructure;

/// <summary>
/// IToolExecutor implementation backed by registered MCP servers.
/// Tool name convention passed to the LLM: "{serverName}.{toolName}".
/// The executor splits on the first '.' to route the call to the right server.
/// </summary>
public sealed class RealMcpToolExecutor : IToolExecutor
{
    private readonly McpClientManager _manager;

    public RealMcpToolExecutor(McpClientManager manager) => _manager = manager;

    public async Task<string> ExecuteAsync(
        string toolName,
        Dictionary<string, object> arguments,
        CancellationToken ct = default)
    {
        var dot = toolName.IndexOf('.');
        if (dot <= 0 || dot == toolName.Length - 1)
            return $"[Tool error: invalid tool name '{toolName}'. Expected format: 'serverName.toolName']";

        var serverName = toolName[..dot];
        var bareToolName = toolName[(dot + 1)..];

        IReadOnlyDictionary<string, object?> typedArgs = arguments
            .ToDictionary(kv => kv.Key, kv => (object?)kv.Value);

        return await _manager.CallToolAsync(serverName, bareToolName, typedArgs, ct);
    }

    public string GetToolDescriptions() => _manager.GetAllToolDescriptions();
}
