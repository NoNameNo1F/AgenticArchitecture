# Requirements

> Functional and non-functional requirements. Each requirement has a unique ID.
> The Business Analyst references these IDs when writing task files.
> Update this file when requirements are added, changed, or removed — note the sprint and reason.

---

## Functional Requirements

### Authentication & Authorisation

| ID | Requirement |
|----|-------------|
| FR-AUTH-001 | All `/api/agent/**`, `/api/providers/**`, `/api/agent/mcp/**` endpoints require a valid `X-Api-Key` header |
| FR-AUTH-002 | `/health` and `/swagger/**` are public (no key required) |
| FR-AUTH-003 | Valid keys are configured via `Agent:ApiKeys` (comma-separated); use `dotnet user-secrets` in development |

### Query & Reasoning

| ID | Requirement |
|----|-------------|
| FR-QUERY-001 | Clients can submit a query via `POST /api/agent/query`; the system selects a reasoning pattern and returns an answer |
| FR-QUERY-002 | Clients can continue an existing session via `POST /api/agent/sessions/{id}/continue` (multi-turn conversation) |
| FR-QUERY-003 | Clients can retrieve full conversation history via `GET /api/agent/sessions/{id}/history` |
| FR-QUERY-004 | Supported reasoning patterns: ChainOfThought, ReAct, PlanAndExecute, Reflection |

### LLM Provider Management

| ID | Requirement |
|----|-------------|
| FR-PROV-001 | Clients can CRUD LLM providers via `/api/providers/**` |
| FR-PROV-002 | Supported provider types: Mock, Anthropic, OpenAI, Ollama, Zhipu, Gemini |
| FR-PROV-003 | Exactly one provider is the active default at any time |

### MCP Tool Integration

| ID | Requirement |
|----|-------------|
| FR-MCP-001 | Clients can register an MCP server via `POST /api/agent/mcp/servers` (spawns stdio process at runtime) |
| FR-MCP-002 | Clients can unregister a server via `DELETE /api/agent/mcp/servers/{name}` |
| FR-MCP-003 | Tool names exposed to the ReAct agent follow the format `{serverName}.{toolName}` |

_Add feature areas and IDs as the product grows._

---

## Non-Functional Requirements

### Performance

| ID | Requirement |
|----|-------------|
| NFR-PERF-001 | API p95 response time < 300 ms under normal load |
| NFR-PERF-002 | System must handle _[N]_ concurrent users without degradation |

### Security

| ID | Requirement |
|----|-------------|
| NFR-SEC-001 | All endpoints require authentication unless explicitly marked public |
| NFR-SEC-002 | Authorization checked server-side on every request — no client-only gating |
| NFR-SEC-003 | Passwords stored as bcrypt hashes — never in plaintext |
| NFR-SEC-004 | All API communication over TLS in production |

### Reliability

| ID | Requirement |
|----|-------------|
| NFR-REL-001 | Service availability ≥ 99.5% (excluding planned maintenance) |
| NFR-REL-002 | All database operations wrapped in transactions for consistency |

### Observability

| ID | Requirement |
|----|-------------|
| NFR-OBS-001 | All requests logged with correlation ID, method, path, status, duration |
| NFR-OBS-002 | Auth failures logged with user context (no passwords) |
| NFR-OBS-003 | Unhandled exceptions logged with full context before returning 500 |

### Accessibility (if UI)

| ID | Requirement |
|----|-------------|
| NFR-A11Y-001 | All UI must meet WCAG 2.1 AA |

---

## Requirement Change Log

| Date | ID | Change | Reason |
| ---- | -- | ------ | ------ |
| 2026-06-03 | FR-AUTH-001..003 | Added | Sprint 1 — TASK0006 API key auth implemented |
| 2026-06-03 | FR-QUERY-001..004 | Added | Sprint 1 — core reasoning + multi-turn conversation implemented |
| 2026-06-03 | FR-PROV-001..003 | Added | Sprint 1 — provider CRUD + LLM client factory implemented |
| 2026-06-03 | FR-MCP-001..003 | Added | Sprint 1 — TASK0004 real MCP tool execution implemented |
