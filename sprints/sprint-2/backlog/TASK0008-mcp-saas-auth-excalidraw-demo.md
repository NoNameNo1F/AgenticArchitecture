# TASK0008 — mcp - MCP SaaS authorization and Excalidraw workflow demo

**Agent:** agent-tech-lead (spec) → agent-software-engineer → agent-security-auditor (gate) → agent-qa (gate)
**Sprint:** 2
**Status:** backlog
**Dependencies:** TASK0004 (MCP tool execution), TASK0006 (auth), TASK0007 (chat interface)

## User Story

As a platform administrator setting up an MCP integration,
I want to understand and configure how the agent authorises calls to external SaaS APIs through MCP servers,
So that I can connect third-party tools (such as Excalidraw) and demonstrate end-to-end agentic workflows that produce real artefacts.

As a demo user,
I want to ask the agent to "draw a workflow diagram" and see it appear live in Excalidraw,
So that I can show stakeholders how the platform connects reasoning to real-world SaaS actions.

## Acceptance Criteria

### MCP Authorization Architecture
- [ ] A `MCP Authorization Flow` ADR is written to `knowledge/architecture/decisions/` explaining the two supported patterns:
  - **Pattern A — Token Forwarding**: the Keycloak JWT Bearer token from the browser request is forwarded as-is in `Authorization: Bearer <token>` on all MCP tool calls; MCP servers validate it against the same Keycloak realm
  - **Pattern B — Token Exchange (RFC 8693)**: the platform exchanges the user's Keycloak token for a third-party SaaS token via a configured OAuth 2.0 token-exchange endpoint; the resulting token is used for that MCP server only
- [ ] `McpServerConfig` entity extended with `AuthMode` enum (`TokenForward | TokenExchange | ApiKey | None`)
- [ ] For `TokenExchange` mode: `TokenExchangeEndpoint`, `ClientId`, `ClientSecret` (from secrets manager) stored on the config record
- [ ] For `ApiKey` mode: `ApiKeyHeaderName` and `ApiKeySecretRef` (resolved from env var) stored on config record
- [ ] Auth headers injected by the MCP client layer before each tool call; no auth logic in the agent or domain layer

### Excalidraw MCP Server
- [ ] A new MCP server `src/AgentIntelligent.McpServer.Excalidraw/` is implemented with the following tools:
  - `excalidraw.create_diagram(title: string, elements: ExcalidrawElement[]): DiagramUrl` — creates a new diagram via the Excalidraw API and returns a shareable URL
  - `excalidraw.update_diagram(diagramId: string, elements: ExcalidrawElement[]): DiagramUrl` — replaces elements in an existing diagram
  - `excalidraw.list_shapes(): ShapeDescriptor[]` — returns the supported element types and their schemas so the LLM knows what to generate
- [ ] Tool schemas include JSON Schema descriptions for each parameter so the LLM can generate valid `ExcalidrawElement[]` payloads
- [ ] Auth mode for the Excalidraw MCP server defaults to `ApiKey` using env var `EXCALIDRAW_API_KEY`
- [ ] Docker Compose entry for the Excalidraw MCP server added; health check included

### Demo Flow (E2E Acceptance)
- [ ] User sends: `"Create a workflow diagram showing the OAuth 2.1 PKCE login flow for our platform"`
- [ ] Agent (via ReAct or PlanAndExecute) calls `excalidraw.list_shapes()`, then `excalidraw.create_diagram()`
- [ ] Activity feed shows both tool calls in real time with input args and result URL
- [ ] A clickable Excalidraw URL appears in the assistant reply bubble
- [ ] The diagram contains at minimum: Browser, Keycloak IdP, and API nodes connected with labelled arrows
- [ ] E2E Playwright test covers this flow with a mock Excalidraw API

### Documentation
- [ ] `keycloak/README.md` updated with the MCP auth flow explanation and sequence diagram (Mermaid)
- [ ] `docker-compose.yml` comments updated to describe each service's auth role

## Out of Scope
- Real-time collaborative Excalidraw editing (multi-user cursors)
- Excalidraw Plus subscription features
- OAuth 2.0 PKCE flow for Pattern B (client-credentials only in this sprint)
- Automatic token refresh for Pattern B (deferred)
