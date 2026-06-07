# Component: chat-session

**Container:** API (ASP.NET Core 8)
**Owner:** agent-tech-lead
**Last reviewed:** 2026-06-06

## Responsibility

Owns the full lifecycle of a chat session: creation, per-turn message handling (user input → pattern classification → LLM orchestration → assistant reply), file upload validation and storage, real-time activity event streaming via SSE, and session configuration (provider, model, effort).

## Boundaries

- **Owns:** `chat_sessions`, `session_turns`, `activity_event_records` tables; `/api/chat/sessions/*` endpoint group; `ChatFacade`, `PatternClassifier`, `FileValidator`, `IFileStorage`, `IActivityEventBus`, `ActivityEventBus`
- **Does NOT own:** LLM provider configuration (owned by `llm-provider` component); user identity and authentication (owned by `auth` component); the reasoning orchestrator internals (owned by `reasoning` component)

## Internal building blocks

- **`ChatEndpoints`** — Minimal API group; validates HTTP requests, delegates to `ChatFacade`, returns typed `SessionResponse`; owns SSE stream handler
- **`ChatFacade`** — Application orchestrator: save user turn → classify pattern → run orchestrator → save assistant turn → drain and persist activity events
- **`PatternClassifier`** — Calls `IReasoningOrchestrator` with effort-aware prompt; 5 s timeout → ReAct fallback; Low effort short-circuits to ChainOfThought
- **`FileValidator`** — Static utility: MIME allow-list, size (≤ 20 MB), count (≤ 5), magic-byte sniffing (PNG/JPEG/WEBP/PDF/ZIP-block)
- **`IFileStorage` / `FileStorage`** — Abstracts session-scoped file persistence; implementation writes to `/tmp/session-{id}/`; application layer has zero `System.IO` imports
- **`IActivityEventBus` / `ActivityEventBus`** — In-process `Channel<IAgentActivityEvent>` pub/sub keyed by session ID; bounded 500, DropOldest; ChatFacade publishes, SSE handler subscribes
- **`ApiKeyAuthenticationHandler`** — Custom auth scheme; reads `X-Api-Key` header or `?token=` query param; sets `sub` claim; used by SSE EventSource clients
- **`SecurityHeadersMiddleware`** — Adds `X-Content-Type-Options`, `X-Frame-Options: DENY`, `Referrer-Policy`, and production-only HSTS

## How it talks to others

- `ChatFacade` → `IReasoningOrchestrator` (Application port) — calls `ProcessAsync` for LLM-driven agent execution
- `ChatFacade` → `IChatSessionRepository` (Domain port) — persists sessions, turns, activity records
- `PatternClassifier` → `IReasoningOrchestrator` — single-shot classification call with 5 s timeout
- `ChatEndpoints` → `ILlmProviderRepository` — validates `providerId` on PATCH config
- `FileStorage` → `/tmp/` filesystem — writes uploaded files; deleted on session DELETE

## Invariants (do not break without an ADR)

1. `IActivityEventBus.Subscribe` is called **before** any events are published in `ChatFacade.SendMessageAsync` — ensures no events are lost from the channel.
2. All `System.IO` calls are confined to `Infrastructure` layer — the `Application` layer accesses files only via `IFileStorage`.
3. `PatternClassifier` always falls back to `"ReAct"` on timeout or error — never propagates an exception to the caller.
4. `FileValidator.SniffMimeAsync` must be called before writing any uploaded bytes to storage — magic-byte check gate enforced at endpoint layer.
5. `GetSub(ctx)` is the only authorised source of `userId` in endpoint handlers — raw query strings must never be used as identity.

## Open questions

- `ToTurnResponse` exposes absolute `/tmp/session-{id}/` paths (F5) — strip to filename only before production (Sprint 3).
- Integration tests (HTTP-level 403/401, EF repository coverage) deferred to Sprint 3.

## Linked decisions

- (none — no cross-cutting ADR required for this component)

## Linked SPECs that touched this component

- `sprints/sprint-2/backlog/TASK0007-chat-unified-agent-interface-spec.md`
