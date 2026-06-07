# Component: webapp

**Container:** Webapp (Next.js 14 — separate deployable from the .NET API)
**Owner:** agent-tech-lead
**Last reviewed:** 2026-06-07

## Responsibility

The webapp is the browser-facing frontend and proxy layer for the agentic architecture demo. It renders the `/demo` route — a full-page chat interface — and exposes Next.js Route Handlers that proxy all API calls to the .NET backend, injecting the `X-Api-Key` header server-side so the credential never reaches the browser.

## Boundaries

- **Owns:** `webapp/app/`, `webapp/components/`, `webapp/lib/`, `webapp/public/`
- **Does NOT own:**
  - Authentication / identity (Keycloak or equivalent — not yet integrated)
  - Business logic (all reasoning, LLM invocation, and tool execution belong to the .NET API service)
  - LLM inference (MCP service / provider integrations)
  - Database (PostgreSQL is owned by the API/Infrastructure layer)
  - File storage persistence (files uploaded via the webapp are stored transiently in the backend container's `/tmp`; the webapp holds no state)

## Internal building blocks

See `component.mmd` for the diagram. In words:

- **Proxy Route Handlers** (`webapp/app/api/chat/sessions/`) — six Next.js Route Handlers that forward browser requests to the backend API, injecting `X-Api-Key` server-side. Handles GET list, POST create, GET detail, POST messages (multipart), GET SSE stream, PATCH config, PATCH tools.
- **Page components** (`webapp/app/demo/`) — the single demo page (`page.tsx`) orchestrates session lifecycle state, SSE stream management, and renders the three-column layout (sidebar / conversation / info panel).
- **Shared UI components** (`webapp/components/`) — `SessionSidebar`, `ConversationView`, `QueryInput`, `InfoPanel`, `SessionConfigBar`, `AttachmentChip`, `ActivityCard`, `StepCard`, `PatternBadge`. All components use CSS token classes from `globals.css`; no hardcoded hex values.
- **API client** (`webapp/lib/api.ts`) — thin typed wrapper over `fetch`. Calls the Next.js proxy routes (not the backend directly). Contains no credentials. Exports: `listSessions`, `createSession`, `getSessionDetail`, `sendMessage`, `openSseStream`, `patchSessionConfig`, `patchSessionTools`, `getProviders`, `getMcpServers`.
- **Types** (`webapp/lib/types.ts`) — TypeScript interfaces matching the .NET backend response DTOs: `ChatSessionSummary`, `ChatSessionDetail`, `SessionTurn`, `ActivityEvent`, `SendMessageResponse`, `SessionConfigResponse`, `ToolsUpdateRequest`, `ToolsUpdateResponse`, `ProviderResult`, `McpServerInfo`, `ConversationMessage`, `AttachmentMeta`.
- **Design tokens** (`webapp/app/globals.css`, `tailwind.config.js`) — CSS custom properties for color, spacing, radius, and shadow tokens; Tailwind theme extensions for token-named utility classes.

## How it talks to others

- **Browser → Next.js proxy routes** — Browser calls `/api/chat/sessions/*` on the same Next.js origin (no CORS). Proxy Route Handlers are server-side only.
- **Next.js proxy routes → .NET API** — Each Route Handler fetches `BACKEND_URL/api/chat/sessions/*` with `X-Api-Key: BACKEND_API_KEY` injected from server-side environment variables. `BACKEND_URL` and `BACKEND_API_KEY` never appear in browser-bundled code.
- **Browser → SSE stream (via proxy)** — Browser opens a `fetch` + `ReadableStream` reader to `GET /api/chat/sessions/{id}/stream`. The Route Handler pipes the backend `text/event-stream` response body directly; no buffering.
- **Browser → Next.js proxy → .NET API (file upload)** — Multipart `FormData` is forwarded raw (no re-encoding) using `request.body` piped with `duplex: 'half'` on the POST messages route.

## Invariants (do not break without an ADR)

1. `X-Api-Key` MUST only appear in server-side Next.js Route Handler files (`webapp/app/api/**`). It must never appear in `webapp/lib/api.ts`, any component file, or any file with a `NEXT_PUBLIC_` prefix.
2. `BACKEND_URL` and `BACKEND_API_KEY` are server-side environment variables only. No `NEXT_PUBLIC_` variant may be created for either.
3. All webapp components MUST use CSS token classes defined in `globals.css` (via Tailwind config). No hardcoded hex colour values (`#rrggbb`, `rgb(...)`) in any `.tsx` or `.css` file outside `globals.css`. Enforced by `webapp/__tests__/design-tokens.test.ts`.
4. Multipart file upload bodies MUST be forwarded raw through the proxy — never re-encoded as JSON. Re-encoding corrupts the multipart boundary and loses binary file content.
5. The SSE stream proxy MUST pipe `upstream.body` directly as a `ReadableStream` response. No buffering or re-chunking of the event stream.
6. Old deprecated proxy routes (`/api/sessions/`, `/api/stream/`) return `410 Gone` and must not be reinstated.

## Open questions

- Multi-tab SSE support: if the same session is open in two tabs, each tab opens its own SSE connection. The backend handles this (channel per session), but the client has no de-duplication. Deferred.
- `sessionId` in URL params: would enable shareable session links and proper browser back-button behaviour. Currently held only in React state. Deferred.
- SSE auto-reconnect with `Last-Event-ID`: if the stream drops mid-turn, the user must retry manually. Deferred until an external event broker is added.

## Linked decisions

- (none — proxy pattern and server-side credential injection are established project invariants, not a new ADR-worthy decision)

## Linked SPECs that touched this component

- `sprints/sprint-3/backlog/TASK0009-webapp-demo-ui-ux-design-alignment.md`
- `sprints/sprint-3/backlog/TASK0010-llm-provider-mock-default-prevents-real-inference.md`
- `sprints/sprint-3/backlog/TASK0011-webapp-chat-api-wiring.md`
- `sprints/sprint-3/backlog/TASK0011-webapp-chat-api-wiring-spec.md`
