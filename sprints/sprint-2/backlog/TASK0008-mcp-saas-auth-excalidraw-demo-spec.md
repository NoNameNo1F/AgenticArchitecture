# SPEC: TASK0008 — mcp - MCP SaaS authorization and Excalidraw workflow demo

**Owner:** agent-tech-lead
**Status:** Draft
**Related ADR:** knowledge/architecture/decisions/0001-mcp-auth-patterns.md
**Linked task:** sprints/sprint-2/backlog/TASK0008-mcp-saas-auth-excalidraw-demo.md

---

## 1. Context

MCP servers call external SaaS APIs on behalf of the authenticated user. The platform must forward or exchange the user's Keycloak JWT without leaking credentials or losing per-user audit trails. The Excalidraw integration is the first concrete SaaS use case and provides a compelling demo: the agent draws a live workflow diagram in response to a natural-language prompt.

Applicable constraints:
- Secrets must never be stored in the database or source; only env var names are stored
- Token exchange responses must never be written to logs
- All new endpoints require Keycloak JWT Bearer auth
- EF Core migrations append-only

---

## 2. Goals & Non-goals

**Goals:**
- `McpServerConfig` extended with `AuthMode` and per-mode credential fields
- Pattern A (TokenForward): Keycloak JWT forwarded as-is to MCP server
- Pattern B (TokenExchange): RFC 8693 exchange; result cached in memory
- Pattern C (ApiKey): static key read from env var, injected as a configurable header
- New `AgentIntelligent.McpServer.Excalidraw` project with 3 MCP tools
- E2E demo: agent draws PKCE flow diagram via Excalidraw
- ADR `0001-mcp-auth-patterns.md` written

**Non-goals:**
- OAuth 2.0 PKCE for token exchange (client-credentials only this sprint)
- Automatic token refresh for Pattern B
- Real-time collaborative Excalidraw editing
- Excalidraw Plus subscription features

---

## 2.5 Solution Approach

### 2.5.1 Approach in plain language

`McpServerConfig` gains an `AuthMode` enum column. The `IMcpClient` implementation is wrapped by a new `McpAuthDecorator` that reads the auth mode and injects the correct `Authorization` header before each outbound stdio/HTTP tool call. For TokenForward it extracts the Bearer token from the current `HttpContext`. For TokenExchange it delegates to `ITokenExchangeService`, which calls the configured RFC 8693 endpoint and caches the result. For ApiKey it resolves the env var by name at call time. The Excalidraw MCP server is a new project that uses ApiKey mode.

### 2.5.2 Alternatives considered

| Option | Why rejected |
|--------|--------------|
| Store SaaS tokens in DB | Short-lived tokens; DB storage adds latency and a sensitive-data liability |
| Pre-shared service-account token | Loses per-user audit trail; violates least-privilege |
| OAuth PKCE for token exchange | Requires browser redirect; not viable for server-side MCP calls |
| Inject auth in agent layer | Violates layering; domain must not know about HTTP auth |

### 2.5.3 Diagrams

**Pattern A — Token Forwarding:**

```mermaid
sequenceDiagram
    Browser->>API: POST /api/chat/.../messages [Bearer user_jwt]
    API->>McpAuthDecorator: ExecuteTool(toolName, args)
    McpAuthDecorator->>IHttpContextAccessor: ExtractBearerToken()
    McpAuthDecorator->>McpServer: stdio call [Authorization: Bearer user_jwt]
    McpServer->>Keycloak: ValidateToken(user_jwt) [/realms/agent]
    Keycloak-->>McpServer: valid (sub, roles)
    McpServer-->>McpAuthDecorator: ToolResult
    McpAuthDecorator-->>API: ToolResult
    API-->>Browser: SSE activity.tool_result
```

**Pattern B — Token Exchange (RFC 8693):**

```mermaid
sequenceDiagram
    Browser->>API: POST /api/chat/.../messages [Bearer user_jwt]
    API->>McpAuthDecorator: ExecuteTool(toolName, args)
    McpAuthDecorator->>TokenExchangeService: GetToken(userId, serverName, user_jwt)
    TokenExchangeService->>IMemoryCache: Get(userId|serverName)
    alt cache miss
        TokenExchangeService->>ExternalIdP: POST /token [grant_type=token-exchange, subject_token=user_jwt, client_id, client_secret]
        ExternalIdP-->>TokenExchangeService: saas_access_token (exp)
        TokenExchangeService->>IMemoryCache: Set(userId|serverName, token, exp-60s)
    end
    TokenExchangeService-->>McpAuthDecorator: saas_access_token
    McpAuthDecorator->>ExcalidrawMcpServer: stdio call [Authorization: Bearer saas_access_token]
    ExcalidrawMcpServer->>ExcalidrawAPI: REST [X-Api-Key: resolved_key]
    ExcalidrawAPI-->>ExcalidrawMcpServer: DiagramUrl
    ExcalidrawMcpServer-->>McpAuthDecorator: ToolResult {url}
    McpAuthDecorator-->>API: ToolResult
    API-->>Browser: SSE activity.tool_result {url}
```

**Excalidraw demo E2E flow:**

```mermaid
sequenceDiagram
    User->>Browser: "Create a PKCE flow diagram"
    Browser->>API: POST /api/chat/sessions/{id}/messages
    API->>PatternClassifier: classify → PlanAndExecute
    API->>AgentOrchestrator: Run(PlanAndExecute)
    AgentOrchestrator->>McpAuthDecorator: excalidraw.list_shapes()
    McpAuthDecorator->>ExcalidrawMCP: list_shapes [ApiKey]
    ExcalidrawMCP-->>AgentOrchestrator: ShapeDescriptor[]
    AgentOrchestrator->>McpAuthDecorator: excalidraw.create_diagram(title, elements[])
    McpAuthDecorator->>ExcalidrawMCP: create_diagram [ApiKey]
    ExcalidrawMCP->>ExcalidrawAPI: POST /diagrams
    ExcalidrawAPI-->>ExcalidrawMCP: {id, url}
    ExcalidrawMCP-->>AgentOrchestrator: DiagramUrl
    AgentOrchestrator-->>API: FinalAnswer + url
    API-->>Browser: SSE activity.complete + assistant message with link
```

### 2.5.4 Runtime walk-through

1. User registers Excalidraw MCP server via `POST /api/agent/mcp/servers` with `authMode: "ApiKey"`, `apiKeyHeaderName: "X-Api-Key"`, `apiKeySecretRef: "EXCALIDRAW_API_KEY"`
2. User sends: "Create a workflow diagram showing the OAuth 2.1 PKCE login flow"
3. `PatternClassifier` returns `PlanAndExecute`
4. Agent calls `excalidraw.list_shapes()` → `McpAuthDecorator` resolves `EXCALIDRAW_API_KEY` from env, injects `X-Api-Key` header → Excalidraw MCP server returns shape descriptors
5. Agent generates `ExcalidrawElement[]` array from shape schema
6. Agent calls `excalidraw.create_diagram(title, elements)` → Excalidraw MCP calls REST API → returns `{ id, url }`
7. SSE streams `activity.tool_call` (list_shapes), `activity.tool_result` (shapes), `activity.tool_call` (create_diagram), `activity.tool_result` (url)
8. Assistant message bubble shows the Excalidraw URL as a clickable link

### 2.5.5 Failure modes

| Failure | Detection | Response |
|---------|-----------|----------|
| Token exchange endpoint unreachable | HTTP timeout (10 s) | 502, `activity.error`, log without token values |
| Cached token expired early (clock skew) | 401 from MCP server | Invalidate cache, retry once |
| `EXCALIDRAW_API_KEY` env var missing | Startup validation | Fail fast at startup if `authMode=ApiKey` and env var unresolvable |
| Excalidraw API rate limit | 429 response | Tool error with `retry-after` hint |
| Invalid `ExcalidrawElement[]` schema | JSON Schema validation in MCP server | Tool error with validation message |
| `ExchangeClientSecret` accidentally logged | Code review + log scrubbing | Hard-block in security gate: secret ref must be env var name only |

### 2.5.6 C3 component impact

- **Infrastructure**: new `McpAuthDecorator` wrapping `IMcpClient`; new `TokenExchangeService`
- New deployable: `AgentIntelligent.McpServer.Excalidraw` (new C3 component)
- **Api**: `PATCH /api/agent/mcp/servers/{name}` extended with auth fields

---

## 3. Data model

```sql
ALTER TABLE mcp_server_configs
    ADD COLUMN auth_mode VARCHAR(20) NOT NULL DEFAULT 'None',
    ADD COLUMN token_exchange_endpoint TEXT,
    ADD COLUMN exchange_client_id TEXT,
    ADD COLUMN exchange_client_secret_ref TEXT,   -- env var NAME only, never value
    ADD COLUMN api_key_header_name TEXT,
    ADD COLUMN api_key_secret_ref TEXT;            -- env var NAME only, never value
```

Authorization policies:
- `mcp_server_configs`: read by any authenticated user; write (create/update/delete) by admin only
- Secret ref fields masked in API responses (replace with `"***"` when non-null)

---

## 4. API contracts

### PATCH /api/agent/mcp/servers/{name}
Update auth configuration for a registered MCP server.
- Auth: Bearer JWT, admin role required
- Request:
```json
{
  "authMode": "TokenExchange",
  "tokenExchangeEndpoint": "https://idp.example.com/token",
  "exchangeClientId": "mcp-client",
  "exchangeClientSecretRef": "MCP_CLIENT_SECRET",
  "apiKeyHeaderName": null,
  "apiKeySecretRef": null
}
```
- Response 204

### GET /api/agent/mcp/servers (existing, extended response)
- Secret ref fields returned as `"***"` when non-null
- `authMode` included in each server object

### Excalidraw MCP tools (stdio MCP protocol):

**`excalidraw.list_shapes()`**
- Returns: `ShapeDescriptor[]` — each has `type`, `requiredFields`, `optionalFields`, `jsonSchema`

**`excalidraw.create_diagram(title: string, elements: ExcalidrawElement[])`**
- Returns: `{ diagramId: string, url: string }`

**`excalidraw.update_diagram(diagramId: string, elements: ExcalidrawElement[])`**
- Returns: `{ url: string }`

---

## 5. UI contracts

No new pages. Changes to existing UI (via TASK0007 chat interface):
- `AssistantBubble` renders Excalidraw URL as a clickable pill with external-link icon when `excalidrawUrl` prop is set
- `ActivityCard` for `activity.tool_call` shows: server name badge, tool name in monospace, truncated args (200 chars max)
- MCP server registration form (existing admin page) gains `AuthMode` dropdown and conditional fields

---

## 6. Permissions matrix

| Action | Anon | Authed | Member | Admin |
|--------|------|--------|--------|-------|
| Register MCP server | ❌ | ❌ | ❌ | ✅ |
| Update MCP auth config | ❌ | ❌ | ❌ | ✅ |
| List MCP servers | ❌ | ✅ | ✅ | ✅ |
| Use MCP tools in session | ❌ | ✅ | ✅ | ✅ |
| View tool call details in activity feed | ❌ | ✅ (own session) | ✅ (own) | ✅ |

---

## 7. Test plan

**Unit tests:**
- `McpAuthDecoratorTests`: TokenForward injects Bearer from HttpContext; TokenExchange calls service; ApiKey resolves env var and injects correct header; None injects nothing
- `TokenExchangeServiceTests`: cache hit returns cached token without calling endpoint; cache miss calls endpoint and caches result; 401 from server invalidates cache and retries once
- `ExcalidrawMcpServerTests`: `list_shapes` returns valid schema; `create_diagram` serialises elements correctly; missing API key throws at startup

**Integration tests:**
- `PATCH /api/agent/mcp/servers/excalidraw` with ApiKey config → 204, config persisted; GET returns `***` for secretRef
- `PATCH` as non-admin → 403
- Tool call with TokenForward → outbound call contains user JWT in Authorization header
- Tool call with ApiKey → outbound call contains resolved API key

**E2E:**
- Given: Excalidraw MCP server registered with ApiKey mode, `EXCALIDRAW_API_KEY` set to mock value
- Given: mock Excalidraw API server returns `{ id: "d1", url: "https://excalidraw.com/#d1" }`
- When: user sends "Create a PKCE flow diagram"
- Then: activity feed shows `excalidraw.list_shapes` and `excalidraw.create_diagram` tool calls
- Then: assistant reply contains clickable Excalidraw URL
- Then: diagram elements include at minimum Browser, Keycloak IdP, and API nodes

**Security tests:**
- Token exchange response body not present in any log output
- `exchange_client_secret_ref` field never echoed as plaintext in GET response
- Non-admin attempting `PATCH` auth config → 403
- Excalidraw MCP server with missing `EXCALIDRAW_API_KEY` → startup fails with clear error

---

## 8. Out-of-scope risks

- **Token refresh for Pattern B**: tokens expire; user must re-authenticate. Deferred to Sprint 3.
- **API key rotation**: requires env var update and container restart. Acceptable for Sprint 2.
- **Excalidraw API schema drift**: `ExcalidrawElement` schema may change. Pin the API version; add integration test that validates the schema on CI.
