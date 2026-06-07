# SPEC: TASK0004 — mcp - Real MCP tool execution

**Owner:** agent-tech-lead
**Status:** Approved
**Linked task:** sprints/sprint-1/backlog/TASK0004-mcp-tool-execution.md

## 1. Context
The ReAct reasoner calls `IToolExecutor.ExecuteAsync(toolName, args)` during its Thought→Action loop. Currently `MockToolExecutor` returns hardcoded strings. This task replaces it with a real implementation backed by the `ModelContextProtocol` .NET SDK, which communicates with user-configured MCP servers over stdio transport.

The system runs locally (not SaaS) so the user registers their own MCP servers (filesystem, web search, Obsidian, etc.) by providing a command + args. The `McpClientManager` starts those processes and keeps clients alive for the session.

Constraints: `ModelContextProtocol` 0.1.x targets .NET 9+. The project targets .NET 8 in `constraints.md`. We will target net9.0 in the solution since the runtime is already .NET 9 SDK (confirmed by build output `net9.0`).

## 2. Goals & Non-goals
- Goals: wire real tool calls through MCP; runtime add/remove servers; list available tools
- Non-goals: SSE/HTTP transport, MCP auth, streaming tool results

## 2.5 Solution Approach

### 2.5.1 Approach in plain language
`McpClientManager` is a singleton that holds a `ConcurrentDictionary<string, IMcpClient>` keyed by server name. When a server is registered, it starts a `StdioClientTransport` process and stores the connected `IMcpClient`. `RealMcpToolExecutor` calls `GetToolDescriptions()` by querying all registered clients and caches the results. When `ExecuteAsync("serverName.toolName", args)` is called, it splits the tool name, finds the right client, and calls the tool.

Tool name convention: `{serverName}.{toolName}` — the ReAct LLM is given this format in its system prompt.

### 2.5.2 Alternatives considered

| Option | Why rejected |
|--------|--------------|
| One MCP client per tool call | Process startup overhead per call; MCP servers are stateful |
| SSE transport | Requires servers to expose HTTP — too complex for local setup |
| Register servers via config file only | User wants to add/remove at runtime without restart |

### 2.5.3 Sequence diagram

```mermaid
sequenceDiagram
    participant UI as API caller
    participant EP as McpEndpoints
    participant MGR as McpClientManager
    participant RE as ReActReasoner
    participant EX as RealMcpToolExecutor
    participant SRV as MCP Server (stdio)

    UI->>EP: POST /api/agent/mcp/servers {name, command, args}
    EP->>MGR: RegisterAsync(name, command, args)
    MGR->>SRV: spawn process + connect StdioClientTransport
    MGR-->>EP: ok

    UI->>EP: POST /api/agent/query {query: "find files..."}
    EP->>RE: ExecuteReasoningAsync
    RE->>EX: ExecuteAsync("filesystem.search_files", {query:"..."})
    EX->>MGR: GetClient("filesystem")
    MGR-->>EX: IMcpClient
    EX->>SRV: CallToolAsync("search_files", args)
    SRV-->>EX: result
    EX-->>RE: result string
```

### 2.5.4 Runtime walk-through
1. User registers `filesystem` server: `POST /api/agent/mcp/servers` `{"name":"filesystem","command":"npx","args":["-y","@modelcontextprotocol/server-filesystem","/home"]}`
2. `McpClientManager.RegisterAsync` spawns the process, calls `McpClientFactory.CreateAsync(StdioClientTransport)`.
3. User sends query: `"Find all C# files in src/"`
4. Orchestrator → ReAct pattern → first LLM call produces `Action: filesystem.search_files(query="*.cs")`
5. `RealMcpToolExecutor.ExecuteAsync("filesystem.search_files", {query:"*.cs"})` splits on first `.`, looks up client `filesystem`, calls `client.CallToolAsync("search_files", args)`.
6. Result appended to scratchpad, next iteration produces `Final Answer`.

### 2.5.5 Failure modes

| Failure | Detection | Response |
|---------|-----------|----------|
| Server process exits | `IMcpClient` call throws | Remove from registry, return error string to reasoner |
| Unknown server name | Key not in dict | Return `[Tool error: server 'X' not registered]` |
| Tool not found on server | SDK throws | Catch, return `[Tool error: tool 'Y' not found]` |
| Server registration with duplicate name | Key exists | Return 409 from endpoint |

### 2.5.6 C3 component impact
- New component: `McpIntegration` inside Infrastructure container
- `IToolExecutor` interface already exists in `AgenticArchitecture` core — no change to interface

## 3. Data model
No new database tables. `McpClientManager` is in-memory (singleton). Server registrations are lost on restart (Phase 1 — persistence deferred to a later task).

## 4. API contracts

### POST /api/agent/mcp/servers
```
Request:  { "name": string, "command": string, "args": string[] }
Response: 200 { "name": string, "toolCount": int, "tools": string[] }
          409 { "type": "ConflictError", "message": "Server 'X' already registered" }
```

### DELETE /api/agent/mcp/servers/{name}
```
Response: 204
          404 if not registered
```

### GET /api/agent/mcp/servers
```
Response: 200 [{ "name": string, "toolCount": int, "tools": string[] }]
```

## 5. UI contracts
N/A — API only.

## 6. Permissions matrix
| Action | Public |
|--------|--------|
| Register server | ✅ (auth gate TASK0006) |
| Remove server | ✅ (auth gate TASK0006) |
| List servers | ✅ (auth gate TASK0006) |

## 7. Test plan
- Unit: `RealMcpToolExecutor` — tool name splitting, unknown server returns error string, exception from client returns error string (mock `IMcpClient`)
- Unit: `McpClientManager` — duplicate registration returns conflict, remove non-existent returns false
- Integration: deferred (requires Node.js MCP server process in CI)

## 8. Out-of-scope risks
- MCP server process management (zombie processes if app crashes) — accepted for Phase 1; add `IHostedService` cleanup later
- Server registrations lost on restart — accepted; persistence in TASK0005 scope
