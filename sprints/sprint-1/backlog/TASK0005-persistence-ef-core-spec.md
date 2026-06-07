# SPEC: TASK0005 — persistence - EF Core + PostgreSQL persistence

**Owner:** agent-tech-lead
**Status:** Approved
**Linked task:** sprints/sprint-1/backlog/TASK0005-persistence-ef-core.md

## 1. Context
All data is currently in-memory — sessions and provider config reset on every restart. This task introduces EF Core 8 + PostgreSQL 16 repositories that implement the existing domain interfaces, preserving Clean Architecture (domain owns interfaces, infrastructure provides implementations).

## 2. Goals & Non-goals
- Goals: durable sessions, conversation turns, and provider config
- Non-goals: multi-tenancy, caching layer, read replicas

## 2.5 Solution Approach

### 2.5.1 Approach in plain language
Add `AgentDbContext` to `AgentIntelligent.Infrastructure`. Map `QuerySession`, `ConversationTurn`, and `LlmProvider` aggregates to tables using EF Core Owned Entity Types for value objects. Implement `EfQuerySessionRepository` and `EfLlmProviderRepository`. DI resolves EF repos when `ConnectionStrings:Default` is present, otherwise falls back to in-memory (preserves zero-config dev experience).

### 2.5.2 Alternatives considered

| Option | Why rejected |
|--------|--------------|
| Dapper + raw SQL | More boilerplate, no migrations, violates ORM constraint in `knowledge/stack.md` |
| SQLite for dev | Dialect differences cause migration issues; PostgreSQL in dev matches production |
| EF Core with MongoDB | No PostgreSQL — violates constraints |

### 2.5.3 ER diagram

```mermaid
erDiagram
    query_sessions {
        uuid id PK
        text query_value
        text selected_pattern
        text selection_reason
        text final_answer
        text error_message
        text status
        timestamptz created_at
        timestamptz completed_at
    }
    conversation_turns {
        uuid id PK
        uuid session_id FK
        text role
        text content
        timestamptz timestamp
        int order_index
    }
    llm_providers {
        uuid id PK
        text name
        text provider_type
        text model_id
        text api_key_value
        text base_url
        boolean is_default
        boolean is_active
        timestamptz created_at
    }
    query_sessions ||--o{ conversation_turns : "has"
```

### 2.5.4 Runtime walk-through
1. `POST /api/agent/query` → `ProcessQueryCommandHandler.HandleAsync`
2. `QuerySession.Create(query)` — domain object created
3. `EfQuerySessionRepository.SaveAsync(session)` — EF tracks entity, `SaveChangesAsync` persists to PostgreSQL
4. Orchestrator runs, `session.Complete(answer)` — adds `ConversationTurn` to `_turns`
5. `EfQuerySessionRepository.UpdateAsync(session)` — EF detects changes, persists turn + status update
6. App restarts → `GET /api/agent/sessions` loads from PostgreSQL, history intact

### 2.5.5 Failure modes

| Failure | Detection | Response |
|---------|-----------|----------|
| DB unreachable on startup | `CanConnectAsync` in health check | `/health` returns 503 |
| Migration not applied | EF throws schema error | 500 with logged migration hint |
| Concurrent update conflict | `DbUpdateConcurrencyException` | Retry once then return 500 |

### 2.5.6 C3 component impact
- `AgentIntelligent.Infrastructure` — new `Persistence/Ef/` folder with DbContext + EF repos
- `AgentIntelligent` (API) — `Program.cs` adds health check for DB

## 3. Data model
See ER diagram above. All IDs are UUID. `api_key_value` stored as plaintext in this phase (env-var injection means it is never committed to source).

Migration: `0001_InitialSchema`

## 4. API contracts
No new endpoints. `/health` gains a DB connectivity check:
```
GET /health
200: { "status": "Healthy", "checks": { "database": "Healthy" } }
503: { "status": "Unhealthy", "checks": { "database": "Unhealthy: ..." } }
```

## 5. UI contracts
N/A.

## 6. Permissions matrix
N/A — internal persistence, no new endpoints.

## 7. Test plan
- Integration test: `EfQuerySessionRepository_SaveAndReload_PreservesAllFields` using `WebApplicationFactory` + Respawn + real PostgreSQL (test DB, not prod)
- Integration test: `EfLlmProviderRepository_SetDefault_UpdatesPreviousDefault`
- Health check test: DB healthy returns 200, DB unreachable returns 503

## 8. Out-of-scope risks
- No encryption at rest for `api_key_value` — accepted for Phase 1 (local deployment, not SaaS)
- No soft-delete / audit log — deferred
