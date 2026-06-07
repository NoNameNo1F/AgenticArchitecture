# Security Review: TASK0007 — Unified Chat Interface

**Reviewed by:** agent-security-auditor
**Date:** 2026-06-06 (re-review after F1–F4 fixes applied)
**Spec:** sprints/sprint-2/backlog/TASK0007-chat-unified-agent-interface-spec.md

## Scope

New `/api/chat/sessions/*` endpoint family, `ChatFacade`, `FileValidator`, `ActivityEventBus`,
`PatternClassifier`, EF Core migration, and `SecurityHeadersMiddleware`.

## Checklist

### Secrets management

- [x] No hardcoded API keys in any application code
- [x] `appsettings.Development.json` contains only a placeholder comment — **F3 FIXED**
- [x] `.gitignore` covers `appsettings.Development.json`, `.env`, and `secrets/` — **F3 FIXED**
- [x] All secrets read from `IConfiguration` / environment variables
- [x] No credentials accessible from client-facing code paths

### Authentication & sessions

- [x] Every protected endpoint behind `.RequireAuthorization()`
- [x] `ApiKeyAuthenticationHandler` reads `X-Api-Key` header; falls back to `?token=` query param for EventSource clients and validates it through the same key-set check — **F1 FIXED**
- [x] Handler sets `ClaimTypes.NameIdentifier` and `sub` claims so `GetSub()` always returns a validated identity — **F1 FIXED**
- [x] Raw `ctx.Request.Query["token"]` fallback as userId removed from SSE endpoint — **F1 FIXED**
- [x] Ownership check server-side via centralised `GetOwnedSessionAsync` helper
- [x] Admin bypass via single `IsOwnerOrAdmin` — no duplicated role logic

### Authorisation

- [x] Every session-scoped endpoint verifies `session.UserId == sub` claim
- [x] `Enum.TryParse<Effort>` rejects unknown effort values with 400
- [x] Permissions matrix negative tests exist in test suite (SessionOwnershipTests)

### Input validation

- [x] Path traversal prevented: `Path.GetFileName` applied before constructing paths
- [x] File size limit (≤ 20 MB) enforced before reading bytes
- [x] File count limit (≤ 5) enforced
- [x] MIME magic-byte sniffing implemented in `FileValidator.SniffMimeAsync` — **F2 FIXED**
- [x] ZIP magic (`PK\x03\x04`) always rejected regardless of declared MIME type — **F2 FIXED**
- [x] PNG, JPEG, WEBP, PDF magic bytes verified against declared MIME type — **F2 FIXED**

### Output encoding

- [x] Error responses via `ProblemDetail` helper — no stack traces exposed
- [x] `ExceptionHandlingMiddleware` catches unhandled exceptions
- [ ] `ToTurnResponse` includes absolute server filesystem paths — **F5** (accepted for Sprint 2 demo)

### Transport & headers

- [x] `SecurityHeadersMiddleware` sets `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: strict-origin-when-cross-origin` — **F4 FIXED**
- [x] HSTS (`max-age=63072000; includeSubDomains`) added in non-Development environments — **F4 FIXED**
- [x] Middleware registered before `UseAuthentication` in pipeline — **F4 FIXED**
- [x] CORS explicitly restricts to `localhost:3000` and `webapp:3000`

### Dependencies

- [x] No raw SQL string concatenation — EF Core used throughout
- [x] No new dependencies added without Tech Lead visibility

### Logging & monitoring

- [x] Auth failures propagate through standard ASP.NET Core 401 pipeline
- [ ] No server-side audit log for 403 ownership failures — **F6** (formally accepted for Sprint 2)

## Findings

| # | Severity | Description | Status |
| --- | --- | --- | --- |
| F1 | HIGH | SSE raw `?token=` assigned as userId without validation | ✅ FIXED |
| F2 | HIGH | MIME validation header-only; no magic-byte sniffing | ✅ FIXED |
| F3 | MEDIUM | Dev secret in tracked file; no `.gitignore` | ✅ FIXED |
| F4 | MEDIUM | Security headers missing from middleware pipeline | ✅ FIXED |
| F5 | LOW | `ToTurnResponse` exposes absolute `/tmp/` paths in response | Deferred — accepted for Sprint 2 demo |
| F6 | LOW | No audit log for 403 ownership failures | Formally accepted for Sprint 2 |

## Outcome

**[x] APPROVED** — F1, F2, F3, F4 fixed and verified. F5 deferred to production hardening.
F6 formally accepted for Sprint 2. No blocking issues remain.
