using System.Collections.Concurrent;
using System.Text.Json;
using AgenticArchitecture.Abstractions;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Client;

namespace AgenticArchitecture.Infrastructure;

/// <summary>
/// Singleton that manages connected MCP clients keyed by user-provided server name.
/// Uses StdioClientTransport — spawns the server process on registration and keeps the
/// client alive for the lifetime of the registration.
/// </summary>
public sealed class McpClientManager : IMcpServerRegistry, IAsyncDisposable
{
    private sealed record ServerEntry(
        IMcpClient Client,
        IReadOnlyList<string> ToolNames,
        IReadOnlyList<McpToolInfo> Tools);

    private readonly ConcurrentDictionary<string, ServerEntry> _servers = new();
    private readonly ILoggerFactory _loggerFactory;
    private readonly ILogger<McpClientManager> _logger;

    public McpClientManager(ILoggerFactory loggerFactory)
    {
        _loggerFactory = loggerFactory;
        _logger        = loggerFactory.CreateLogger<McpClientManager>();
    }

    // ── IMcpServerRegistry ─────────────────────────────────────────────────

    public async Task<IReadOnlyList<string>> RegisterAsync(
        string name,
        string command,
        IEnumerable<string> args,
        CancellationToken ct = default)
    {
        if (_servers.ContainsKey(name))
            throw new InvalidOperationException($"MCP server '{name}' is already registered.");

        _logger.LogInformation("Registering MCP server '{Name}': {Command} {Args}",
            name, command, string.Join(" ", args));

        var transport = new StdioClientTransport(
            new StdioClientTransportOptions
            {
                Name      = name,
                Command   = command,
                Arguments = args.ToList()
            },
            _loggerFactory);

        var client = await McpClientFactory.CreateAsync(transport, null, _loggerFactory, ct);

        var tools = await McpClientExtensions.ListToolsAsync(client, null, ct);
        var toolNames = tools.Select(t => t.Name).ToList();
        var toolInfos  = tools.Select(t => new McpToolInfo(
            Name:            $"{name}.{t.Name}",
            Description:     t.Description,
            InputSchemaJson: t.JsonSchema.ValueKind == System.Text.Json.JsonValueKind.Undefined
                ? null
                : t.JsonSchema.ToString())).ToList();

        var entry = new ServerEntry(client, toolNames, toolInfos);
        if (!_servers.TryAdd(name, entry))
        {
            // Race condition — dispose the newly-created client
            if (client is IAsyncDisposable ad) await ad.DisposeAsync();
            throw new InvalidOperationException($"MCP server '{name}' was registered concurrently.");
        }

        _logger.LogInformation("MCP server '{Name}' registered with {Count} tools: {Tools}",
            name, toolNames.Count, string.Join(", ", toolNames));

        return toolNames;
    }

    public async Task<bool> UnregisterAsync(string name, CancellationToken ct = default)
    {
        if (!_servers.TryRemove(name, out var entry))
            return false;

        _logger.LogInformation("Unregistering MCP server '{Name}'", name);
        if (entry.Client is IAsyncDisposable ad)
            await ad.DisposeAsync();

        return true;
    }

    public IReadOnlyList<RegisteredServerInfo> GetRegisteredServers()
        => _servers
            .Select(kv => new RegisteredServerInfo(kv.Key, kv.Value.ToolNames, kv.Value.Tools))
            .ToList();

    // ── Tool execution (used by RealMcpToolExecutor) ───────────────────────

    /// <summary>
    /// Calls a tool on the named server.
    /// Tool name format: the bare tool name (server name is resolved separately).
    /// </summary>
    public async Task<string> CallToolAsync(
        string serverName,
        string toolName,
        IReadOnlyDictionary<string, object?> args,
        CancellationToken ct)
    {
        if (!_servers.TryGetValue(serverName, out var entry))
            return $"[Tool error: MCP server '{serverName}' is not registered]";

        _logger.LogInformation(
            "MCP tool call: {Server}.{Tool} args={Args}",
            serverName, toolName, JsonSerializer.Serialize(args));

        try
        {
            var result = await McpClientExtensions.CallToolAsync(
                entry.Client, toolName,
                args,
                null, null, ct);

            // Concatenate all text content blocks from the result
            var text = result.Content
                .OfType<ModelContextProtocol.Protocol.TextContentBlock>()
                .Select(c => c.Text)
                .DefaultIfEmpty("[no text content]")
                .Aggregate((a, b) => a + "\n" + b);

            _logger.LogInformation(
                "MCP tool call succeeded: {Server}.{Tool} responseLength={Length}",
                serverName, toolName, text.Length);

            return text;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "MCP tool call failed: {Server}.{Tool}", serverName, toolName);
            return $"[Tool error: {ex.Message}]";
        }
    }

    /// <summary>
    /// Returns a prompt-ready tool catalogue for the LLM.
    /// Format: one tool per line — "serverName.toolName: description [schema]"
    /// </summary>
    public string GetAllToolDescriptions()
    {
        if (_servers.IsEmpty)
            return "No MCP tools available. Register a server via POST /api/agent/mcp/servers.";

        var lines = new List<string>();
        foreach (var (serverName, entry) in _servers)
        {
            foreach (var tool in entry.Tools)
            {
                var desc   = string.IsNullOrWhiteSpace(tool.Description) ? "(no description)" : tool.Description;
                var schema = string.IsNullOrWhiteSpace(tool.InputSchemaJson) ? "" : $" | params: {tool.InputSchemaJson}";
                lines.Add($"{tool.Name}: {desc}{schema}");
            }
        }
        return string.Join("\n", lines);
    }

    // ── IAsyncDisposable ───────────────────────────────────────────────────

    public async ValueTask DisposeAsync()
    {
        foreach (var kv in _servers)
        {
            if (kv.Value.Client is IAsyncDisposable ad)
                try { await ad.DisposeAsync(); } catch { /* best-effort */ }
        }
        _servers.Clear();
    }
}
