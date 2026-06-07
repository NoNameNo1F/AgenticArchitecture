# TASK0004 — mcp - Real MCP tool execution

**Agent:** agent-tech-lead (spec) → agent-software-engineer (implementation)
**Sprint:** 1
**Status:** backlog
**Dependencies:** TASK0003 (test project must exist)

## User Story
As a user,
I want the ReAct reasoning agent to call real tools via MCP servers I configure at runtime,
So that agent tool calls actually retrieve real data instead of returning mock strings.

## Acceptance Criteria

- [ ] `IMcpServerRegistry` interface allows registering/unregistering MCP servers at runtime
- [ ] `McpClientManager` wraps `ModelContextProtocol` SDK, manages server lifecycle (start/stop stdio transport)
- [ ] `RealMcpToolExecutor` implements `IToolExecutor` using registered MCP servers
- [ ] `POST /api/agent/mcp/servers` — register a new MCP server (name, command, args)
- [ ] `DELETE /api/agent/mcp/servers/{name}` — remove a registered server
- [ ] `GET /api/agent/mcp/servers` — list active servers and their tools
- [ ] Tool call is routed to the correct server by tool name prefix `{serverName}.{toolName}`
- [ ] DI can switch between `MockToolExecutor` and `RealMcpToolExecutor` via config flag `Agent:UseMockTools`
- [ ] SPEC.md written and approved before implementation

## Out of Scope
- MCP OAuth/authentication between client and server
- SSE (HTTP) transport (stdio only for now)
- Tool result streaming
