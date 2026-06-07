# TASK0006 — auth - API key authentication middleware

**Agent:** agent-tech-lead (spec) → agent-software-engineer → agent-security-auditor (gate)
**Sprint:** 1
**Status:** backlog
**Dependencies:** TASK0003 (test project)

## User Story
As a developer deploying AgentIntelligent on a host accessible to others,
I want all agent endpoints protected by an API key,
So that only authorised callers can trigger reasoning or read sessions.

## Acceptance Criteria

- [ ] `ApiKeyAuthenticationHandler` reads `X-Api-Key` header and validates against configured keys
- [ ] Valid API keys stored in `appsettings` / env var `Agent:ApiKeys` (comma-separated list)
- [ ] All `/api/agent/**` endpoints require authentication
- [ ] `/health`, `/swagger` remain public
- [ ] 401 returned with `WWW-Authenticate: ApiKey` when key is missing or invalid
- [ ] Auth failures logged server-side (no key value in logs)
- [ ] Unit tests: missing key → 401, wrong key → 401, valid key → passes through
- [ ] Security gate sign-off in `sprints/sprint-1/backlog/security-review-TASK0006.md`
- [ ] SPEC.md written and approved before implementation

## Out of Scope
- JWT / OAuth2
- Per-key rate limits
- Key rotation UI
