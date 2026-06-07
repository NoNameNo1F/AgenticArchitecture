# SPEC: TASK0006 — auth - API key authentication middleware

**Owner:** agent-tech-lead
**Status:** Approved
**Linked task:** sprints/sprint-1/backlog/TASK0006-auth-api-key.md

## 1. Context
All `/api/agent/**` endpoints are currently open. The system runs locally but may be exposed on a LAN or via tunnel. API key auth provides a lightweight, stateless protection layer suitable for a locally-hosted tool without full OAuth infrastructure.

Constraint from `knowledge/constraints.md`: `NFR-SEC-001` — all endpoints require auth unless explicitly marked public.

## 2. Goals & Non-goals
- Goals: protect all agent endpoints with API key; keep swagger + health public
- Non-goals: JWT/OAuth, per-key permissions, key rotation UI, rate-limiting per key

## 2.5 Solution Approach

### 2.5.1 Approach in plain language
Use ASP.NET Core's `IAuthenticationHandler` extension point. Register an `ApiKeyAuthenticationHandler` under the scheme `ApiKey`. Apply `[Authorize(AuthenticationSchemes = "ApiKey")]` to the agent endpoint group (or use a policy). Valid keys are a comma-separated list read from `IConfiguration["Agent:ApiKeys"]`. No database lookup — validation is O(n) set membership with a `HashSet<string>` loaded at startup.

### 2.5.2 Alternatives considered

| Option | Why rejected |
|--------|--------------|
| Simple middleware with short-circuit | Cannot integrate with ASP.NET Core's auth pipeline; harder to test |
| JWT Bearer | Overkill for local single-user tool; requires key management infrastructure |
| IP allow-list | Breaks on dynamic IPs; less explicit than a shared secret |

### 2.5.3 Flow diagram

```mermaid
sequenceDiagram
    participant C as Client
    participant MW as ApiKeyAuthenticationHandler
    participant EP as Endpoint

    C->>MW: Request + X-Api-Key: abc123
    MW->>MW: Load valid keys from IConfiguration
    alt key valid
        MW-->>EP: AuthenticationResult.Success(principal)
        EP-->>C: 200 response
    else key missing or invalid
        MW-->>C: 401 WWW-Authenticate: ApiKey
    end
```

### 2.5.4 Runtime walk-through
1. `appsettings.Development.json`: `"Agent": { "ApiKeys": "dev-key-1,dev-key-2" }` (no real secrets committed — use `dotnet user-secrets` for real values).
2. `Program.cs` calls `builder.Services.AddAuthentication("ApiKey").AddScheme<ApiKeyAuthenticationOptions, ApiKeyAuthenticationHandler>("ApiKey", _ => { })`.
3. Agent endpoint group: `.RequireAuthorization()`.
4. Request arrives with `X-Api-Key: dev-key-1` → handler validates → 200.
5. Request with missing/wrong key → 401.

### 2.5.5 Failure modes

| Failure | Detection | Response |
|---------|-----------|----------|
| `Agent:ApiKeys` not configured | `HashSet` is empty | All requests return 401 (fail-secure) |
| Empty key value in `Agent:ApiKeys` | Filter empty strings on parse | Ignored silently |

### 2.5.6 C3 component impact
- New: `src/AgentIntelligent/Presentation/Auth/ApiKeyAuthenticationHandler.cs`
- Modified: `Program.cs` — adds auth services + policy
- Modified: `AgentEndpoints.cs` — `.RequireAuthorization()` on the agent group

## 3. Data model
No DB tables. Keys are configuration-only.

## 4. API contracts
All `/api/agent/**` endpoints gain:
- **Required header:** `X-Api-Key: <key>`
- **401 response:** `{ "type": "AuthenticationError", "message": "Invalid or missing API key" }` + `WWW-Authenticate: ApiKey`

Public endpoints (no key required):
- `GET /health`
- `GET /swagger/**`

## 5. UI contracts
N/A.

## 6. Permissions matrix
| Endpoint group | No key | Valid key |
|----------------|--------|-----------|
| `/api/agent/**` | 401 | ✅ |
| `/health` | ✅ | ✅ |
| `/swagger/**` | ✅ | ✅ |

## 7. Test plan
- Unit: missing `X-Api-Key` → 401
- Unit: wrong key → 401
- Unit: valid key → `AuthenticationResult.Success`
- Unit: `Agent:ApiKeys` empty → all keys invalid
- Integration: full endpoint call with valid key passes through

## 8. Out-of-scope risks
- Keys stored in appsettings.Development.json could be committed — mitigated by `.gitignore` rule and `dotnet user-secrets` guidance in README
