# Sprint 3 Summary

**Sprint:** 3
**Date closed:** 2026-06-07
**Status:** Complete

---

## Tasks completed

| Task | Title | Status |
| --- | --- | --- |
| TASK0009 | Demo UI/UX design alignment | Done |
| TASK0010 | Mock LLM provider seeded as default when API key absent | Done |
| TASK0011 | Webapp wired to new chat sessions API | Done |

---

## What shipped

### TASK0009 — UI/UX Design Alignment (P1 bug)

Applied the canonical design token system across all webapp components:

- CSS custom properties (`:root` + `.dark`) added to `webapp/app/globals.css`, matching the `00-tokens` frame in `knowledge/design/design-system.pen`.
- Tailwind config extended with token aliases: `bg-card`, `bg-elevated`, `bg-page`, `border-border`, `text-primary`, `text-text-muted`, `accent`, `accent-success`, `accent-warning`, `accent-destructive`.
- Border radii standardised via Tailwind utilities: `rounded-tag` (4 px), `rounded-btn` (8 px), `rounded-card` (12 px).
- Updated components: `PatternBadge`, `StepCard`, `ConversationView`, `SessionSidebar`, `InfoPanel`, `QueryInput`, `webapp/app/demo/page.tsx` — all hardcoded hex values removed; all styling expressed via token classes.
- Design gate passed: all items in the `rules/ux-ui-design-skill.md` quality checklist verified.

**Files changed:** `webapp/app/globals.css`, `tailwind.config.js`, `webapp/components/StepCard.tsx`, `webapp/components/InfoPanel.tsx`, `webapp/components/ConversationView.tsx`, `webapp/components/QueryInput.tsx`, `webapp/components/SessionSidebar.tsx`, `webapp/app/demo/page.tsx`.

---

### TASK0010 — Mock LLM Provider Fix (P0 bug)

Corrected silent fallback to Mock provider when `ANTHROPIC_API_KEY` is absent:

- `SeedProvidersAsync` in `src/AgentIntelligent.Infrastructure/Infrastructure/DependencyInjection.cs` changed so Mock provider is always seeded with `isDefault: false`, regardless of API key presence.
- Scoped service resolution fixed: `SeedProvidersAsync` now uses `services.CreateScope()` to obtain the scoped `ILlmProviderRepository`, preventing lifetime mismatch errors at startup.
- When `ANTHROPIC_API_KEY` is set, Anthropic Claude is seeded as `isDefault: true`; Mock remains available but inactive.
- When `ANTHROPIC_API_KEY` is absent, no provider has `isDefault: true`; the webapp `InfoPanel` detects this and displays an onboarding banner prompting configuration.
- No new database migration required (`is_default` column already existed).

**Files changed:** `src/AgentIntelligent.Infrastructure/Infrastructure/DependencyInjection.cs`, `webapp/components/InfoPanel.tsx`, `webapp/app/demo/page.tsx`.

---

### TASK0011 — Webapp Chat API Wiring (P0 bug)

Full rewrite of the webapp network layer to consume the `/api/chat/sessions/*` backend delivered in TASK0007:

**Proxy layer (new `webapp/app/api/chat/sessions/` tree):**

| Route Handler file | Method | Purpose |
| --- | --- | --- |
| `sessions/route.ts` | GET | List sessions |
| `sessions/route.ts` | POST | Create session |
| `sessions/[id]/route.ts` | GET | Get session detail |
| `sessions/[id]/messages/route.ts` | POST | Send message (multipart) |
| `sessions/[id]/stream/route.ts` | GET | SSE activity stream |
| `sessions/[id]/config/route.ts` | PATCH | Update provider/model/effort |
| `sessions/[id]/tools/route.ts` | PATCH | Update tool allowlist |

`X-Api-Key` injected server-side only in every Route Handler. Never exposed to the browser.

Old proxy routes (`app/api/sessions/`, `app/api/stream/`) removed (return `410 Gone`).

**`webapp/lib/api.ts`:** full rewrite — all `/api/agent/*` calls replaced with `/api/chat/sessions/*` calls via the Next.js proxy. `BACKEND_URL` and `API_KEY` constants removed from this file entirely.

**`webapp/lib/types.ts`:** old DTOs (`QueryHistoryItem`, old `SessionDetail`, `ReasoningStep`, old `ConversationTurn`) replaced with new chat session shapes: `ChatSessionSummary`, `ChatSessionDetail`, `SessionTurn`, `ActivityEvent`, `ActivityEventType`, `SendMessageResponse`, `SessionConfigResponse`, `ToolsUpdateRequest`, `ToolsUpdateResponse`, `ConversationMessage`, `AttachmentMeta`, `CreateSessionRequest`, `EffortTier`.

**New components:**
- `SessionConfigBar` — compact bar above the conversation thread for Provider/Model/Effort selection, with inline popover; calls `PATCH /api/chat/sessions/{id}/config`.
- `AttachmentChip` — file attachment preview chip (name, size, remove button).

**Updated components:**
- `SessionSidebar` — `+` new session button (`data-testid="sidebar-new-session"`), uses `ChatSessionSummary` DTO, shows `lastMessage` preview.
- `QueryInput` — file attachment picker (PNG/JPG/WEBP ≤10 MB, PDF/CSV/TXT/JSON ≤20 MB, max 5 files); multipart submit; client-side MIME/size validation.
- `InfoPanel` — tool toggles now functional via `PATCH /api/chat/sessions/{id}/tools`; optimistic update with revert on error.
- `ConversationView` — renders `ActivityCard` events from SSE stream.
- `webapp/app/demo/page.tsx` — full session lifecycle: create on first message, continue on subsequent; SSE stream re-opened per turn; `handleNewSession` and `handleSessionSelect` handlers.

**Tech Lead inline bug fixes (TASK0011 review):**
- BUG-1: SSE stream was not re-opened for second and subsequent message turns — fixed by moving `startSseStream` outside the `if (!activeSessionId)` guard.
- BUG-2: `duplex: 'half'` incorrectly applied to GET stream proxy (no request body) — removed.
- BUG-3: `SessionSidebar` used raw `fetch` instead of `listSessions` from `lib/api.ts` — replaced.
- BUG-4: `InfoPanel` used raw `fetch` for providers/MCP servers — replaced with `getProviders()` and `getMcpServers()`.

**QA fixes applied:**
- Added missing unit test `selectMoreThanFiveFiles_ShowsError_OnlyAddsUpToLimit` in `QueryInput.test.tsx`.
- Added missing E2E test `sseStream_RendersActivityCard_BeforeFinalAnswer` in `chat-sessions.spec.ts`.
- Replaced banned `page.waitForTimeout(1000)` with assertion-based wait in security E2E test.
- Created `tsconfig.json` at repo root for E2E Playwright TypeScript project.
- Added `@types/node` to root `package.json` `devDependencies` (required by E2E specs using `path`, `fs`, `os`, `Buffer`).

**Test suite:**
- 118+ unit tests (components + api client)
- 27 integration tests (all 6 proxy Route Handlers including 502 paths; X-Api-Key injection verified)
- 8 E2E scenarios (AC1–AC7 + security negative test)
- Static design-token test (`design-tokens.test.ts`) asserts zero hardcoded hex values in new/modified component files

**Infrastructure:** Docker build verified — all 5 containers healthy post-sprint.

---

## Quality gates

| Gate | Task | Outcome |
| --- | --- | --- |
| Design gate (agent-ux-ui-designer) | TASK0009 | APPROVED |
| Code review (agent-tech-lead) | TASK0011 | APPROVED — 4 bugs fixed inline |
| QA (agent-qa) | TASK0011 | APPROVED — 5 fixes applied; all AC1–AC8 covered |
| Security (inline review) | TASK0011 | APPROVED — X-Api-Key verified server-side only |
| CI | All tasks | CLEAN — Docker build healthy, all 5 containers up |

---

## Deferred items from Sprint 2

The following were deferred from Sprint 2:

| Item | Decision |
| --- | --- |
| HTTP-level 403/401 integration tests (WebApplicationFactory) | Still deferred — no blocking need in Sprint 3 |
| EF repository and FileStorage coverage (requires live DB) | Still deferred |
| F5: `ToTurnResponse` strips absolute `/tmp/` paths | Still deferred |
| Typed `PatternClassifierOptions` (IOptions<T>) | Still deferred |
| `DateTimeOffset` for Npgsql `timestamptz` alignment | Still deferred |
| `EffortPolicy` domain class | Still deferred |

None of the above were addressed in Sprint 3. They remain open for a future sprint.

---

## New items deferred from Sprint 3

From TASK0011 spec §8:

| Item | Reason deferred |
| --- | --- |
| SSE auto-reconnect with `Last-Event-ID` replay | Requires external broker (not yet added) |
| Session `sessionId` in URL params (for shareable links) | Out of scope for this sprint; adds routing complexity |
| `useReducer` for demo page state | Maintainability improvement; not required for correctness |
| `/tmp` ephemeral file storage | Shared-volume work deferred to future sprint |
| Concurrent message submission deduplication lock | `isStreaming` guard is sufficient for current usage |

---

## Architecture changes

- New C3 component `webapp` created at `knowledge/architecture/c3-components/webapp/README.md`.
  - Owns: `webapp/app/`, `webapp/components/`, `webapp/lib/`, `webapp/public/`
  - Key responsibility: Next.js 14 App Router frontend and proxy layer; `X-Api-Key` injected server-side only
- No new ADRs required — the proxy-with-server-side-credentials pattern is an established project invariant.
- No C2 changes — the webapp container was already present in the container view.

---

## Constraints discovered / updated

`knowledge/constraints.md` updated with the following new entries (Sprint 3):

| Constraint | Source |
| --- | --- |
| SSE streaming: Next.js App Router requires `duplex: 'half'` for streaming fetch requests with a body | TASK0011 BUG-2 (note: applies only to POST with body, not GET) |
| File upload: multipart bodies must be forwarded raw through the proxy (no re-encoding) | TASK0011 spec §4 |
| Mock LLM provider: always seeds with `isDefault: false`; must never be the silent default | TASK0010 |
| CSS design tokens: all webapp components must use token classes from `globals.css`; no hardcoded hex values | TASK0009 / TASK0011 AC8 |
| `X-Api-Key`: must only appear in Next.js server-side Route Handlers; never in `lib/api.ts` or component files | TASK0011 security constraint |

---

## Current system state (end of Sprint 3)

- All 5 Docker containers healthy: `api`, `db`, `webapp`, `mcp`, `traefik` (or equivalent compose services).
- `localhost:3000/demo` is fully wired to the `/api/chat/sessions/*` backend API.
- Design tokens applied consistently across all webapp components.
- Mock provider no longer silently intercepts requests when no API key is configured.
- Test baseline: 118+ unit, 27 integration, 8 E2E — all passing.
