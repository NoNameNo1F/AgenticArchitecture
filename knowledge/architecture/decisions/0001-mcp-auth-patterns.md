# 0001 — MCP Server Authentication Patterns

**Status:** Accepted
**Date:** 2026-06-04
**Deciders:** Tech Lead, Security Auditor

---

## Context

MCP servers act as bridges between the agent platform and external SaaS APIs. Each tool call the agent makes passes through an MCP server that must authenticate itself to the downstream API on behalf of the requesting user.

Three distinct trust models exist:

1. **Internal MCP servers** (e.g. `filesystem`, `database`) — run inside the same Keycloak realm; the user's JWT is a sufficient credential.
2. **SaaS APIs supporting OAuth federation** (e.g. an IdP that accepts RFC 8693 token exchange) — the user's JWT can be exchanged for a SaaS-specific token.
3. **SaaS APIs with static API keys** (e.g. Excalidraw) — require a pre-shared key; no user-identity mapping.

The platform must support all three without storing secrets in the database or leaking credentials to logs.

---

## Decision

Four `AuthMode` values are supported on `McpServerConfig`:

| Mode | When to use | How it works |
|------|-------------|--------------|
| `None` | Internal/trusted servers with no auth requirement | No header injected |
| `TokenForward` | MCP servers that are Keycloak resource servers in the same realm | Bearer token extracted from current `HttpContext` and forwarded as-is |
| `TokenExchange` | SaaS IdPs supporting RFC 8693 grant | User JWT exchanged for SaaS-specific token via configured endpoint; cached in `IMemoryCache` until `exp - 60 s` |
| `ApiKey` | SaaS APIs with static key auth (e.g. Excalidraw) | API key read from env var by reference (`apiKeySecretRef` stores the env var **name**, never the value); injected as a configurable header |

**Secret storage rule:** `exchange_client_secret_ref` and `api_key_secret_ref` columns store only the environment variable **name**. The actual secret is read from the process environment at call time. These fields are masked as `"***"` in all API responses.

---

## Consequences

**Positive:**
- Covers the full spectrum: internal trusted servers → Keycloak-federated servers → third-party SaaS
- Per-user token identity preserved for `TokenForward` and `TokenExchange`; audit trail maintained
- Secrets never stored in the database; only references stored
- `IMemoryCache` for `TokenExchange` prevents a round-trip to the token endpoint on every tool call

**Negative:**
- Token refresh for `TokenExchange` not implemented in Sprint 2 — tokens expire and the user must re-authenticate
- `TokenForward` requires the MCP server to be registered as a resource server in the Keycloak realm; not suitable for arbitrary third-party SaaS
- `ApiKey` mode provides no per-user audit trail at the SaaS level — all calls appear as the same service identity

---

## Alternatives considered

| Alternative | Reason rejected |
|-------------|----------------|
| Store SaaS access tokens in the database | Short-lived tokens create a stale-data liability; storing them requires encrypting at rest, adding complexity without benefit |
| Pre-shared service-account token for all users | Loses per-user audit trail; violates least-privilege principle |
| Always use `TokenForward` | External SaaS APIs cannot validate Keycloak JWTs — they do not know the realm |
| Hardcode API keys per MCP server in `appsettings.json` | Secrets would be committed to source control; violates OWASP A02 |

---

## Implementation notes

- Auth injection lives in `Infrastructure` layer as `McpAuthDecorator : IMcpClient`
- `ITokenExchangeService` is registered as scoped; `IMemoryCache` is singleton
- `IHttpContextAccessor` is used to extract the current request's Bearer token — must be registered in DI
- The `McpAuthDecorator` must log tool calls (server name, tool name) but **must not log** token values, exchange responses, or resolved API key values
- Security gate hard-block: any log statement containing `exchange_client_secret`, `api_key`, or token payload values must be caught in code review

---

## Linked SPECs

- `sprints/sprint-2/backlog/TASK0008-mcp-saas-auth-excalidraw-demo-spec.md`
