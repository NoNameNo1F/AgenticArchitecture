namespace AgenticArchitecture.Abstractions;

/// <summary>
/// Manages the lifecycle of user-registered MCP servers at runtime.
/// The real implementation connects via stdio transport; the mock does nothing.
/// </summary>
public interface IMcpServerRegistry
{
    /// <summary>Register and connect to a new MCP server.</summary>
    /// <returns>Names of tools available on the newly-registered server.</returns>
    Task<IReadOnlyList<string>> RegisterAsync(
        string name,
        string command,
        IEnumerable<string> args,
        CancellationToken ct = default);

    /// <summary>Disconnect and remove a registered server.</summary>
    /// <returns>True if the server was found and removed; false if it was not registered.</returns>
    Task<bool> UnregisterAsync(string name, CancellationToken ct = default);

    /// <summary>List all currently-registered servers and their tool names.</summary>
    IReadOnlyList<RegisteredServerInfo> GetRegisteredServers();
}

public sealed record RegisteredServerInfo(
    string Name,
    IReadOnlyList<string> ToolNames,
    IReadOnlyList<McpToolInfo> Tools);

/// <summary>Full metadata for one MCP tool, including description and parameter schema.</summary>
public sealed record McpToolInfo(
    string Name,
    string? Description,
    string? InputSchemaJson);
