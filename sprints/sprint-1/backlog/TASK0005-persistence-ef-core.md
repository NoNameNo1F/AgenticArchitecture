# TASK0005 — persistence - EF Core + PostgreSQL persistence

**Agent:** agent-tech-lead (spec) → agent-software-engineer (implementation)
**Sprint:** 1
**Status:** backlog
**Dependencies:** TASK0003 (test project)

## User Story
As a developer,
I want sessions and provider config to survive app restarts,
So that conversation history and provider settings are durable.

## Acceptance Criteria

- [ ] `AgentDbContext` (EF Core 8) with tables: `query_sessions`, `conversation_turns`, `llm_providers`
- [ ] `EfQuerySessionRepository` and `EfLlmProviderRepository` implement the domain interfaces
- [ ] Initial migration created and applies cleanly to a fresh PostgreSQL 16 database
- [ ] `docker-compose.yml` at repo root spins up `postgres:16` service
- [ ] `ConnectionStrings:Default` read from environment / `appsettings.Development.json` (no real secrets committed)
- [ ] DI swaps in-memory repos for EF repos when `ConnectionStrings:Default` is set
- [ ] Integration test: save + reload `QuerySession` round-trip preserves all fields + turns
- [ ] SPEC.md written and approved before implementation

## Out of Scope
- Multi-tenancy / row-level security
- Read replicas
- Full-text search on session content
