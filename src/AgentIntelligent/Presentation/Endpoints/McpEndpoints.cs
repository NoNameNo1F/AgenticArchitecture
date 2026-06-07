using AgenticArchitecture.Abstractions;
using AgenticArchitecture.Infrastructure;

namespace AgentIntelligent.Presentation.Endpoints;

/// <summary>
/// Minimal-API endpoint group for managing runtime MCP server registrations.
/// </summary>
public static class McpEndpoints
{
    public static IEndpointRouteBuilder MapMcpEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/agent/mcp").WithTags("MCP").RequireAuthorization();

        // ── POST /api/agent/mcp/servers ────────────────────────────────────
        group.MapPost("/servers",
            async (RegisterMcpServerRequest request, McpClientManager manager, CancellationToken ct) =>
            {
                try
                {
                    var tools = await manager.RegisterAsync(
                        request.Name, request.Command, request.Args ?? [], ct);

                    return Results.Ok(new McpServerResponse(request.Name, tools.Count, tools));
                }
                catch (InvalidOperationException ex) when (ex.Message.Contains("already registered"))
                {
                    return Results.Conflict(new { type = "ConflictError", message = ex.Message });
                }
            })
            .WithName("RegisterMcpServer")
            .WithSummary("Register and connect a new MCP server")
            .WithDescription("""
                Spawns the MCP server process over stdio and registers its tools.
                Tool names exposed to the ReAct agent will use the format `{serverName}.{toolName}`.

                **Example — filesystem server:**
                ```json
                { "name": "filesystem", "command": "npx", "args": ["-y", "@modelcontextprotocol/server-filesystem", "/your/path"] }
                ```
                """)
            .Produces<McpServerResponse>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status409Conflict);

        // ── DELETE /api/agent/mcp/servers/{name} ───────────────────────────
        group.MapDelete("/servers/{name}",
            async (string name, McpClientManager manager, CancellationToken ct) =>
            {
                var removed = await manager.UnregisterAsync(name, ct);
                return removed ? Results.NoContent() : Results.NotFound();
            })
            .WithName("UnregisterMcpServer")
            .WithSummary("Disconnect and remove a registered MCP server")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound);

        // ── GET /api/agent/mcp/servers ─────────────────────────────────────
        group.MapGet("/servers",
            (McpClientManager manager) =>
            {
                var servers = manager.GetRegisteredServers()
                    .Select(s => new McpServerResponse(s.Name, s.ToolNames.Count, s.ToolNames))
                    .ToList();
                return Results.Ok(servers);
            })
            .WithName("ListMcpServers")
            .WithSummary("List all registered MCP servers and their tools")
            .Produces<IReadOnlyList<McpServerResponse>>(StatusCodes.Status200OK);

        return app;
    }
}

/// <param name="Name">Unique name for this server (used as tool name prefix).</param>
/// <param name="Command">Executable to launch (e.g. "npx", "python", "node").</param>
/// <param name="Args">Arguments passed to the executable.</param>
public sealed record RegisterMcpServerRequest(
    string Name,
    string Command,
    IReadOnlyList<string>? Args);

public sealed record McpServerResponse(
    string Name,
    int ToolCount,
    IReadOnlyList<string> Tools);
