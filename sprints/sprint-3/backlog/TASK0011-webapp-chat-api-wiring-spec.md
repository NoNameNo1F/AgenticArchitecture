# SPEC: TASK0011 — webapp - Webapp chat API wiring

**Owner:** agent-tech-lead
**Status:** Approved
**Related ADR:** (none)
**Linked task:** sprints/sprint-3/backlog/TASK0011-webapp-chat-api-wiring.md

---

## 1. Context

The webapp (`webapp/`) was developed in parallel with TASK0007 but was never updated to use the unified `/api/chat/sessions/*` endpoint family that TASK0007 delivered. Every API call in `webapp/lib/api.ts` targets the deprecated `/api/agent/*` endpoints. As a result, the session-based chat model, file upload, Provider/Model/Effort configuration, and tool toggles are absent from the UI.

This task is a pure frontend and Next.js proxy wiring task — no backend changes are required. The backend API contracts are fully defined in TASK0007-chat-unified-agent-interface-spec.md §4 and §5.

Applicable constraints from `knowledge/constraints.md`:
- `BACKEND_URL` and `BACKEND_API_KEY` are server-side only environment variables. They must never appear in browser-bundled code (no `NEXT_PUBLIC_` prefix).
- The `X-Api-Key` header must be injected exclusively in Next.js Route Handler files — never in client components or `lib/api.ts`.
- Unit test coverage ≥ 80% on all changed files.
- New UI components must reuse the existing CSS token classes established in TASK0009; no new hardcoded hex values.

---

## 2. Goals & Non-goals

**Goals:**
- Replace all `/api/agent/*` calls in `webapp/lib/api.ts` with the new `/api/chat/sessions/*` endpoints.
- Update `webapp/lib/types.ts` to match the TASK0007 session/turn/activity-event shapes.
- Rewrite `webapp/app/api/stream/route.ts` to proxy `GET /api/chat/sessions/{id}/stream` (SSE) rather than the old POST stream.
- Add new Next.js proxy Route Handlers for sessions, messages, config, and tools.
- Wire `webapp/app/demo/page.tsx` to session lifecycle: create on first message, continue on subsequent messages within the same session.
- Add `+` new session button to `SessionSidebar`; clicking it clears the thread and creates a fresh session.
- Add file/image attachment picker to `QueryInput` (PNG/JPG/WEBP ≤10 MB, PDF/CSV/TXT/JSON ≤20 MB).
- Add `SessionConfigBar` component to `demo/page.tsx` for Provider/Model/Effort selection.
- Make `InfoPanel` tool toggles functional via `PATCH /api/chat/sessions/{id}/tools`.
- All new components pass the AC8 regression check: use existing CSS token classes only.

**Non-goals:**
- Any backend changes — TASK0007 backend is complete and unchanged.
- Authentication / session auth (the backend uses `X-Api-Key`; the webapp proxy holds the key server-side).
- Multi-tab SSE support — deferred per TASK0007 §8.
- Permanent file storage — files are transient on the backend.
- Changing any existing provider management pages or routes outside `webapp/`.

---

## 2.5 Solution Approach

### 2.5.1 Approach in plain language

The webapp's network layer (`lib/api.ts`) is rewritten to call new client-facing Next.js proxy endpoints (`/api/chat/*`). Those proxy Route Handlers sit in `webapp/app/api/chat/` and forward requests to the backend, injecting the `X-Api-Key` header server-side. The SSE stream proxy changes from a POST-based proxy to a GET-based pass-through that pipes the backend `text/event-stream` response body directly to the browser. Session state (the current `sessionId`) is lifted into `demo/page.tsx` and shared downward via props and callbacks. The first message of a new thread creates a session; subsequent messages in the same thread reuse the stored `sessionId`. File attachments are collected by `QueryInput`, packaged as `FormData`, and sent via the existing submit path — the proxy Route Handler forwards the multipart body unmodified using `request.body` piped through with `duplex: 'half'`.

### 2.5.2 Alternatives considered

| Option | Why rejected |
|--------|--------------|
| Use `EventSource` on the client and proxy GET SSE via a query-param token | `EventSource` cannot set custom headers; the backend does support `?token=` but this exposes the API key in the browser URL. Keeping the stream as a proxied fetch from Next.js is cleaner and keeps the key server-only. |
| Add `NEXT_PUBLIC_API_KEY` and call backend directly from the browser | Violates the hard constraint that API keys must never be exposed to the browser. Rejected outright. |
| Merge `demo/page.tsx` into the `/chat` route from TASK0007 | TASK0007 spec defines `/chat` as a future route. Keeping the existing `/demo` route avoids breaking the current demo and keeps this task scope-bounded. |
| Store `sessionId` in URL params | Cleaner for sharing links but increases scope (routing changes, back-button behaviour). Deferred; state stays in React for this sprint. |
| Use `useReducer` for all page state | Would improve maintainability for a larger chat page. Deferred; not required for correctness. |

### 2.5.3 Diagrams

**Full message turn sequence (new flow):**

```mermaid
sequenceDiagram
    participant B as Browser (demo/page.tsx)
    participant NP as Next.js Proxy (app/api/chat/*)
    participant BE as Backend (.NET API)

    Note over B,NP: On first message (sessionId is null)
    B->>NP: POST /api/chat/sessions {}
    NP->>BE: POST /api/chat/sessions {X-Api-Key}
    BE-->>NP: 201 { id, effort, enabledTools, ... }
    NP-->>B: 201 { id, effort, enabledTools, ... }
    B->>B: setSessionId(id); open SSE

    Note over B,NP: SSE subscription (opened once per session)
    B->>NP: GET /api/chat/sessions/{id}/stream
    NP->>BE: GET /api/chat/sessions/{id}/stream {X-Api-Key}
    BE-->>NP: 200 text/event-stream (open)
    NP-->>B: 200 text/event-stream (piped)

    Note over B,NP: Send message (text + optional files)
    B->>NP: POST /api/chat/sessions/{id}/messages (multipart)
    NP->>BE: POST /api/chat/sessions/{id}/messages (multipart, X-Api-Key)
    BE-->>NP: 200 { turnId, role, content, chosenPattern }
    NP-->>B: 200 { turnId, role, content, chosenPattern }

    Note over B: SSE events arrive in parallel
    BE-->>NP: SSE: activity.step, activity.tool_call, ...
    NP-->>B: SSE events piped through
    B->>B: render ActivityCard per event
    BE-->>NP: SSE: activity.complete
    NP-->>B: SSE: activity.complete
    B->>B: mark turn as done
```

**Session lifecycle state machine (client-side):**

```mermaid
stateDiagram-v2
    [*] --> NoSession : page load
    NoSession --> CreatingSession : user submits first message
    CreatingSession --> ActiveSession : POST /sessions → 201
    CreatingSession --> NoSession : POST /sessions → error
    ActiveSession --> Streaming : POST /sessions/{id}/messages
    Streaming --> ActiveSession : activity.complete received
    Streaming --> ActiveSession : AbortController cancelled (stop button)
    ActiveSession --> NoSession : user clicks + New Session
    NoSession --> LoadingSession : user clicks sidebar item
    LoadingSession --> ActiveSession : GET /sessions/{id} → 200
    LoadingSession --> NoSession : 404 / error
```

**Proxy route structure:**

```mermaid
flowchart LR
    subgraph Browser
        A[demo/page.tsx]
        B[lib/api.ts]
    end
    subgraph Next.js Route Handlers
        C[app/api/chat/sessions/route.ts<br/>GET list · POST create]
        D[app/api/chat/sessions/id/route.ts<br/>GET detail]
        E[app/api/chat/sessions/id/messages/route.ts<br/>POST send]
        F[app/api/chat/sessions/id/stream/route.ts<br/>GET SSE]
        G[app/api/chat/sessions/id/config/route.ts<br/>PATCH config]
        H[app/api/chat/sessions/id/tools/route.ts<br/>PATCH tools]
    end
    subgraph Backend
        I[.NET API /api/chat/sessions/*]
    end

    A --> B
    B --> C & D & E & F & G & H
    C & D & E & F & G & H --> I
```

### 2.5.4 Runtime walk-through — one full message turn

1. User types "Analyse Q4 data" and attaches `sales.csv` (150 KB). `sessionId` state is `null` (new thread).
2. `submit(text, files)` in `demo/page.tsx` sees `sessionId === null`, calls `api.createSession({})`.
3. `api.createSession` POSTs to `/api/chat/sessions` (Next.js proxy). The Route Handler adds `X-Api-Key`, forwards to backend `POST /api/chat/sessions`. Backend responds 201 with `{ id: "abc", effort: "Balanced", ... }`.
4. `demo/page.tsx` stores `sessionId = "abc"`, immediately opens the SSE stream via `openSseStream("abc", onEvent, abortSignal)`.
5. `openSseStream` calls `/api/chat/sessions/abc/stream` (Next.js GET proxy). The Route Handler adds `X-Api-Key`, fetches `GET /api/chat/sessions/abc/stream` from backend. Backend responds 200 `text/event-stream`. The Route Handler returns a `Response` with the piped `ReadableStream`.
6. Browser reads the SSE stream via `ReadableStream` reader (same pattern as the existing `streamQuery` in `page.tsx`).
7. Back in `submit`, the page calls `api.sendMessage("abc", "Analyse Q4 data", [salesCsvFile])`.
8. `api.sendMessage` builds a `FormData` with `text` field and `files[0]` file blob. POSTs to `/api/chat/sessions/abc/messages` (Next.js proxy). The Route Handler reads the incoming request as a stream (does not parse body), adds `X-Api-Key`, and forwards the raw multipart body to backend `POST /api/chat/sessions/abc/messages` with `duplex: 'half'`. Backend responds 200 `{ turnId, role: "assistant", content: "...", chosenPattern: "ReAct" }`.
9. While steps 7–8 execute, the SSE reader fires `onEvent` callbacks: `activity.start`, `activity.step` (thought), `activity.tool_call` (filesystem.read), `activity.tool_result`, `activity.complete`. Each event is appended to the `activityEvents` state array and rendered as an `ActivityCard`.
10. When the POST in step 8 resolves, the assistant turn content is appended to `messages`. `isStreaming` is set `false`.

### 2.5.5 Failure modes

| Failure | Detection | Response |
|---------|-----------|----------|
| `POST /api/chat/sessions` returns non-2xx | `res.ok === false` in `api.createSession` | Throw `ApiError`; `page.tsx` catch block shows inline error toast; `sessionId` stays `null` |
| `POST /api/chat/sessions/{id}/messages` returns 400 (oversized/wrong MIME) | `res.ok === false`, `res.status === 400` | Throw `ApiError` with backend error body; `QueryInput` shows file validation error below the attachment chips; file is cleared |
| `POST /api/chat/sessions/{id}/messages` returns 403/404 | `res.status 403/404` | Throw `ApiError`; `page.tsx` resets `sessionId` to `null`; user sees "Session expired" toast |
| SSE stream closes unexpectedly (backend restart, network drop) | `ReadableStream` reader returns `done: true` before `activity.complete` | `openSseStream` rejects; `page.tsx` catch sets a streaming error state; retry button shown |
| `PATCH /api/chat/sessions/{id}/config` returns 404 (provider not found) | `res.status === 404` | `SessionConfigBar` shows amber warning banner "Provider unavailable, falling back to default" |
| `PATCH /api/chat/sessions/{id}/tools` fails | `res.ok === false` | `InfoPanel` reverts toggle to previous state; shows error tooltip |
| File exceeds client-side size limit | Checked in `QueryInput` before form submit | Rejected immediately with inline error; no network request made |
| Unsupported MIME type on client | Checked in `QueryInput` `onFileChange` handler | Rejected immediately with inline error; no network request made |
| Next.js proxy cannot reach backend (`BACKEND_URL` unreachable) | `fetch` throws `TypeError` or returns 5xx | Route Handler returns 502 with `{ error: "Backend unreachable" }`; `lib/api.ts` throws `ApiError`; page shows error state |

### 2.5.6 C3 component impact

This task is confined to the `webapp/` Next.js application. It does not touch the `.NET` backend C3 components (`Api`, `Application`, `Domain`, `Infrastructure`). The webapp is a separate deployable unit and its internal structure does not have a formal C3 component README yet.

No existing C3 component READMEs require updates. No new ADR is required — this is a wiring task with no new architectural decisions; the proxy pattern and server-side credential injection are already established by the existing `app/api/stream/route.ts`.

---

## 3. Data model

No database migrations. No new tables or columns. The data shapes are defined by the TASK0007 backend responses and are represented purely as TypeScript interfaces in `webapp/lib/types.ts`.

**Types to remove** (old, mismatched with backend):
- `QueryHistoryItem` — replaced by `ChatSessionSummary`
- `SessionDetail` (old fields: `sessionId`, `query`, `selectedPattern`, `finalAnswer`, `status`) — replaced by `ChatSessionDetail`
- `ReasoningStep` and `StepType` — replaced by `ActivityEvent` and `ActivityEventType`
- `ConversationTurn` (old shape) — replaced by `SessionTurn`

**New types to add** to `webapp/lib/types.ts`:

```typescript
// ── Chat Session DTOs ────────────────────────────────────────────────────────

export type EffortTier = 'Low' | 'Balanced' | 'High';

export interface CreateSessionRequest {
  enabledTools?: string[];
  providerId?: string;
  modelName?: string;
  effort?: EffortTier;
}

export interface ChatSessionSummary {
  id: string;
  createdAt: string;
  closedAt: string | null;
  turnCount: number;
  lastMessage: string | null;
  effort: EffortTier;
  modelName: string | null;
}

export interface SessionTurn {
  id: string;
  role: 'user' | 'assistant';
  content: string;
  chosenPattern: string | null;
  attachmentCount: number;
  createdAt: string;
}

export interface ChatSessionDetail {
  id: string;
  enabledTools: string[];
  providerId: string | null;
  modelName: string | null;
  effort: EffortTier;
  createdAt: string;
  closedAt: string | null;
  turns: SessionTurn[];
}

export interface SendMessageResponse {
  turnId: string;
  role: 'assistant';
  content: string;
  chosenPattern: string | null;
  attachmentCount: number;
}

export interface SessionConfig {
  providerId?: string;
  modelName?: string;
  effort?: EffortTier;
}

export interface SessionConfigResponse {
  providerId: string | null;
  modelName: string | null;
  effort: EffortTier;
}

export interface ToolsUpdateRequest {
  enabled: string[];
}

export interface ToolsUpdateResponse {
  enabled: string[];
}

// ── Activity Events (SSE) ────────────────────────────────────────────────────

export type ActivityEventType =
  | 'activity.start'
  | 'activity.step'
  | 'activity.tool_call'
  | 'activity.tool_result'
  | 'activity.complete'
  | 'activity.error';

export interface ActivityEvent {
  type: ActivityEventType;
  sessionId: string;
  stepIndex: number;
  label: string;
  detail: string | null;
  timestamp: string;
}

// ── Client-side conversation state ──────────────────────────────────────────

export interface ConversationMessage {
  role: 'user' | 'assistant';
  content: string;
  chosenPattern?: string;
  attachments?: AttachmentMeta[];
  isStreaming?: boolean;
  activityEvents?: ActivityEvent[];
}

export interface AttachmentMeta {
  name: string;
  size: number;
  type: string;
}

// ── Provider DTOs (unchanged) ────────────────────────────────────────────────

export interface ProviderResult {
  id: string;
  name: string;
  providerType: string;
  modelId: string;
  apiKeyMasked: string | null;
  baseUrl: string | null;
  isActive: boolean;
  isDefault: boolean;
  createdAt: string;
  updatedAt: string;
}

// ── MCP server DTOs (unchanged) ─────────────────────────────────────────────

export interface McpServerInfo {
  name: string;
  toolCount: number;
  tools: string[];
}
```

---

## 4. API contracts

This section documents the **Next.js proxy Route Handlers** that the browser calls. Each Route Handler forwards to the backend, injecting `X-Api-Key`.

### Proxy route file map

| File | Method | Browser URL | Backend URL |
|------|--------|-------------|-------------|
| `app/api/chat/sessions/route.ts` | GET | `/api/chat/sessions?count=N` | `GET /api/chat/sessions?count=N` |
| `app/api/chat/sessions/route.ts` | POST | `/api/chat/sessions` | `POST /api/chat/sessions` |
| `app/api/chat/sessions/[id]/route.ts` | GET | `/api/chat/sessions/{id}` | `GET /api/chat/sessions/{id}` |
| `app/api/chat/sessions/[id]/messages/route.ts` | POST | `/api/chat/sessions/{id}/messages` | `POST /api/chat/sessions/{id}/messages` |
| `app/api/chat/sessions/[id]/stream/route.ts` | GET | `/api/chat/sessions/{id}/stream` | `GET /api/chat/sessions/{id}/stream` |
| `app/api/chat/sessions/[id]/config/route.ts` | PATCH | `/api/chat/sessions/{id}/config` | `PATCH /api/chat/sessions/{id}/config` |
| `app/api/chat/sessions/[id]/tools/route.ts` | PATCH | `/api/chat/sessions/{id}/tools` | `PATCH /api/chat/sessions/{id}/tools` |

The existing proxy routes (`app/api/sessions/route.ts`, `app/api/stream/route.ts`) are **replaced** by the new `app/api/chat/sessions/` tree. Old files are deleted.

---

### GET /api/chat/sessions

- **Purpose:** List the user's sessions for the sidebar.
- **Request:** optional query param `count` (default 20).
- **Proxy behaviour:** Add `X-Api-Key` header; forward to backend; return response body as-is.
- **Response 200:**
  ```typescript
  { items: ChatSessionSummary[] }
  ```
- **Error handling:** Non-2xx from backend → return same status with `{ error: string }`.

---

### POST /api/chat/sessions

- **Purpose:** Create a new chat session.
- **Request body (JSON):**
  ```typescript
  CreateSessionRequest  // all fields optional
  ```
- **Proxy behaviour:** Parse JSON body; add `X-Api-Key`; forward JSON to backend.
- **Response 201:** `ChatSessionDetail` (subset — id, enabledTools, providerId, modelName, effort, createdAt).
- **Error handling:** 400 from backend forwarded as-is.

---

### GET /api/chat/sessions/[id]

- **Purpose:** Load full session detail (turns + config) when user clicks a sidebar item.
- **Proxy behaviour:** Add `X-Api-Key`; forward GET; return body.
- **Response 200:** `ChatSessionDetail` (full — includes `turns` array).
- **Error handling:** 404 → return 404 `{ error: "Not found" }`; 403 → return 403.

---

### POST /api/chat/sessions/[id]/messages

- **Purpose:** Send a message turn (text + optional files).
- **Request:** `multipart/form-data` — fields `text` (string) and optional `files[]` (File blobs).
- **Proxy behaviour:** **Do not parse or re-encode the body.** Pipe `req.body` directly to the backend fetch using `duplex: 'half'`. Forward `Content-Type` header (including multipart boundary) unchanged. Add `X-Api-Key`.
- **Response 200:** `SendMessageResponse`.
- **Error handling:** 400 (file too large / wrong MIME) forwarded with body; 403/404 forwarded.

---

### GET /api/chat/sessions/[id]/stream

- **Purpose:** Proxy the SSE activity stream for a session.
- **Proxy behaviour:**
  1. Fetch `GET BACKEND/api/chat/sessions/{id}/stream` with `X-Api-Key` header.
  2. If backend returns non-200, return `502`.
  3. Return a `Response` whose body is the backend `ReadableStream` (`upstream.body`), with headers:
     ```
     Content-Type: text/event-stream
     Cache-Control: no-cache
     X-Accel-Buffering: no
     Connection: keep-alive
     ```
  4. Do not buffer. The `ReadableStream` is piped directly; Next.js must not re-compress or chunk.
- **Note:** Unlike the old stream proxy, this is a **GET**, not a POST. `EventSource` is NOT used on the browser side — the browser uses `fetch` + `ReadableStream` reader (same as existing pattern in `page.tsx`) so the key is never in the URL.

---

### PATCH /api/chat/sessions/[id]/config

- **Purpose:** Update provider/model/effort for the active session.
- **Request body (JSON):** `SessionConfig` (partial — only supplied fields updated).
- **Proxy behaviour:** Add `X-Api-Key`; forward JSON PATCH; return body.
- **Response 200:** `SessionConfigResponse`.
- **Error handling:** 400 (invalid effort) forwarded; 404 (provider not found) forwarded with backend warning body.

---

### PATCH /api/chat/sessions/[id]/tools

- **Purpose:** Update the enabled tools list for the active session.
- **Request body (JSON):** `ToolsUpdateRequest` — `{ "enabled": string[] }`.
- **Proxy behaviour:** Add `X-Api-Key`; forward JSON PATCH; return body.
- **Response 200:** `ToolsUpdateResponse`.
- **Error handling:** 400/404 forwarded.

---

### Deleted proxy routes

- `webapp/app/api/sessions/route.ts` — replaced by `app/api/chat/sessions/route.ts`
- `webapp/app/api/sessions/[id]/route.ts` — replaced by `app/api/chat/sessions/[id]/route.ts`
- `webapp/app/api/stream/route.ts` — replaced by `app/api/chat/sessions/[id]/stream/route.ts`

---

## 5. UI contracts

### 5.1 `webapp/lib/api.ts` — full rewrite

All functions replaced. New public surface:

```typescript
// Sessions
export async function listSessions(count?: number): Promise<ChatSessionSummary[]>
export async function createSession(req?: CreateSessionRequest): Promise<ChatSessionDetail>
export async function getSessionDetail(id: string): Promise<ChatSessionDetail | null>

// Messages
export async function sendMessage(
  sessionId: string,
  text: string,
  files?: File[],
): Promise<SendMessageResponse>

// SSE — returns a cleanup function (aborts the stream)
export function openSseStream(
  sessionId: string,
  onEvent: (event: ActivityEvent) => void,
  signal: AbortSignal,
): Promise<void>

// Config & tools
export async function patchSessionConfig(
  sessionId: string,
  config: SessionConfig,
): Promise<SessionConfigResponse>
export async function patchSessionTools(
  sessionId: string,
  enabled: string[],
): Promise<ToolsUpdateResponse>

// Providers (unchanged signature)
export async function getProviders(): Promise<ProviderResult[]>

// MCP servers (unchanged signature)
export async function getMcpServers(): Promise<McpServerInfo[]>
```

`BACKEND` and `API_KEY` constants are removed from `api.ts` — they now live only in Route Handler files. `api.ts` calls the Next.js proxy routes (`/api/chat/sessions/...`), not the backend directly.

---

### 5.2 `webapp/components/SessionSidebar.tsx`

**Updated props interface:**

```typescript
interface SessionSidebarProps {
  currentSessionId: string | null;
  onSelect: (sessionId: string) => void;  // removed firstQuery param (no longer needed)
  onNewSession: () => void;               // NEW: called when + button clicked
  refreshTrigger?: number;
}
```

**Changes:**
- Replace `QueryHistoryItem[]` state with `ChatSessionSummary[]`.
- Add `+` button in the header row (left of the refresh button), with `data-testid="sidebar-new-session"`.
- `+` button calls `onNewSession()` prop — no direct API call from this component.
- Session list items show `lastMessage` preview (truncated) instead of `query` (old field).
- Remove `status` dot (the new DTO does not have a top-level `status`; `closedAt !== null` means closed).
- Show `effort` badge and `modelName` in secondary line of each session item.
- Loading skeleton: three skeleton rows while `loading === true`.
- Empty state: "No conversations yet" with `MessageSquare` icon (unchanged).

---

### 5.3 `webapp/components/QueryInput.tsx`

**Updated props interface:**

```typescript
interface QueryInputProps {
  onSubmit: (text: string, files: File[]) => void;  // files added
  onStop?: () => void;
  isStreaming: boolean;
  disabled?: boolean;
  disabledTooltip?: string;
}
```

**Changes:**
- Add a hidden `<input type="file" accept="...">` with `data-testid="file-input"`.
- Accepted MIME types: `image/png,image/jpeg,image/webp,text/plain,text/csv,application/json,application/pdf`.
- Add paperclip icon button (`Paperclip` from lucide-react) left of the textarea, with `data-testid="attach-button"`, that triggers the hidden file input.
- Selected files displayed as `AttachmentChip` components above the textarea (one chip per file).
- Client-side validation on file selection:
  - Images (PNG/JPG/WEBP): max 10 MB. Error: "Image files must be under 10 MB."
  - Documents (PDF/CSV/TXT/JSON): max 20 MB. Error: "Document files must be under 20 MB."
  - Unsupported MIME: "File type not supported. Allowed: PNG, JPG, WEBP, PDF, CSV, TXT, JSON."
  - Errors displayed as a dismissible inline error below the attachment chips, with `data-testid="file-error"`.
- Max 5 files total (matches backend limit). Attempting to add more shows inline error.
- `onSubmit` called with `(text, pendingFiles)`. After submit, `pendingFiles` cleared.

**New `AttachmentChip` component** (colocated in `webapp/components/AttachmentChip.tsx`):

```typescript
interface AttachmentChipProps {
  file: File;
  onRemove: (file: File) => void;
}
```

- Shows file name (truncated to 20 chars) and size (formatted).
- `X` remove button with `data-testid="attachment-chip-remove"`.
- Uses token classes only: `bg-elevated`, `border-border`, `text-text-muted`, `rounded-tag`.

---

### 5.4 `webapp/components/SessionConfigBar.tsx` (NEW component)

**Props interface:**

```typescript
interface SessionConfigBarProps {
  sessionId: string;
  providerId: string | null;
  modelName: string | null;
  effort: EffortTier;
  providers: ProviderResult[];
  disabled: boolean;  // true while a turn is in progress
  onConfigSaved: (config: SessionConfigResponse) => void;
}
```

**Behaviour:**
- Compact single-line bar rendered above `ConversationView` inside the center column of `demo/page.tsx`.
- Displays: provider name (from `providers` list matching `providerId`), `modelName`, and `effort` badge.
- Click anywhere on the bar (or an edit icon button with `data-testid="config-bar-edit"`) opens an inline popover below the bar.
- Popover contains:
  - Provider dropdown: `<select>` populated from `providers` (active providers only). `data-testid="config-provider-select"`.
  - Model text input. `data-testid="config-model-input"`.
  - Effort segmented control: three buttons `Low | Balanced | High`. `data-testid="config-effort-{low|balanced|high}"`.
  - Save button (`data-testid="config-save"`) calls `patchSessionConfig(sessionId, { providerId, modelName, effort })`.
  - Cancel button closes popover without saving.
- States:
  - `idle`: shows current values as text.
  - `editing`: popover open.
  - `saving`: save button shows spinner; inputs disabled.
  - `warning`: amber banner "Provider unavailable — falling back to platform default" (shown when PATCH returns 404).
- `disabled` prop: bar is non-interactive (pointer-events-none, reduced opacity) while `disabled === true`.
- Uses CSS token classes only: no hardcoded hex values.

---

### 5.5 `webapp/components/InfoPanel.tsx`

**Changes:**
- Add `sessionId: string | null` prop.
- Add `enabledTools: string[]` prop (current tool allowlist for the session).
- Add `onToolsChanged: (enabled: string[]) => void` prop.
- When `sessionId` is not null, render each MCP tool name with a `<input type="checkbox">` toggle checked when the tool name appears in `enabledTools`.
- On toggle change: call `patchSessionTools(sessionId, newEnabledList)`. Optimistic update: flip local state immediately, revert on error.
- Checkbox `data-testid`: `tool-toggle-{toolName}` (kebab-case tool name).
- When `sessionId` is null, checkboxes are rendered but disabled with tooltip "Start a session to configure tools".
- Existing provider display section unchanged.

**Updated props interface:**

```typescript
interface InfoPanelProps {
  sessionId: string | null;
  enabledTools: string[];
  onToolsChanged: (enabled: string[]) => void;
}
```

---

### 5.6 `webapp/app/demo/page.tsx`

**Session lifecycle state added:**

```typescript
const [sessionId, setSessionId] = useState<string | null>(null);
const [sessionConfig, setSessionConfig] = useState<SessionConfigResponse>({
  providerId: null,
  modelName: null,
  effort: 'Balanced',
});
const [enabledTools, setEnabledTools] = useState<string[]>([]);
const [activityEvents, setActivityEvents] = useState<ActivityEvent[]>([]);
```

**`submit` function updated:**
1. If `sessionId === null`: call `createSession({})` first; store returned `id` in `sessionId`, store `enabledTools` from response. Open SSE stream via `openSseStream(id, onEvent, abortSignal)`.
2. If `sessionId !== null`: reuse existing session; SSE stream already open.
3. Call `sendMessage(sessionId, text, files)`.
4. On success: append assistant turn to `messages`.
5. On error: show error state (existing pattern).

**`handleSessionSelect` updated:**
- Call `getSessionDetail(id)` (new API function).
- Populate `messages` from `detail.turns`.
- Set `sessionConfig` from `detail` fields.
- Set `enabledTools` from `detail.enabledTools`.
- Open SSE stream for the selected session.

**New `handleNewSession` function:**
- Close existing SSE stream (abort current `abortRef`).
- Reset `sessionId = null`, `messages = []`, `activityEvents = []`.
- `SessionSidebar.onNewSession` prop wired to this handler.

**`SessionConfigBar` added** between the topbar and `ConversationView`:
```tsx
{sessionId && (
  <SessionConfigBar
    sessionId={sessionId}
    providerId={sessionConfig.providerId}
    modelName={sessionConfig.modelName}
    effort={sessionConfig.effort}
    providers={providers}
    disabled={isStreaming}
    onConfigSaved={(cfg) => setSessionConfig(cfg)}
  />
)}
```

**`InfoPanel` updated call site:**
```tsx
<InfoPanel
  sessionId={sessionId}
  enabledTools={enabledTools}
  onToolsChanged={(tools) => {
    setEnabledTools(tools);
    setRefreshTrigger((n) => n + 1);
  }}
/>
```

---

## 6. Permissions matrix

All session operations require the `X-Api-Key` header which is injected server-side in the proxy. From the browser's perspective there is no authentication UI in this task. The browser never sees the key.

| Action | Without API key (missing env var) | With valid API key |
|--------|----------------------------------|-------------------|
| List sessions | 401 from backend → 502 from proxy → error toast | 200 |
| Create session | 401 → 502 → error state | 201 |
| Send message | 401 → 502 → error state | 200 |
| Stream SSE | 401 → 502 → error state | 200 text/event-stream |
| Patch config | 401 → 502 → error toast in config bar | 200 |
| Patch tools | 401 → 502 → revert toggle | 200 |

---

## 7. Test plan

### Unit tests

All unit tests live in `webapp/__tests__/` and use **Jest + React Testing Library** (existing test setup).

**`lib/api.test.ts`:**
- `listSessions_WhenOk_ReturnsSummaryArray`: mock fetch → 200 → array returned.
- `listSessions_WhenBackendError_Throws`: mock fetch → 500 → throws `ApiError`.
- `createSession_WhenOk_ReturnsDetail`: mock fetch → 201 → detail returned.
- `createSession_WithAllFields_SendsCorrectBody`: verify JSON body sent to proxy.
- `sendMessage_TextOnly_SendsFormData`: verify `FormData` with `text` field, no files.
- `sendMessage_WithFiles_SendsMultipart`: verify `FormData` contains file blobs.
- `patchSessionConfig_WhenOk_ReturnsConfig`: mock → 200 → config returned.
- `patchSessionConfig_WhenProviderNotFound_ThrowsWith404Body`: mock → 404 → throws with body.
- `patchSessionTools_WhenOk_ReturnsEnabled`: mock → 200 → enabled list returned.
- `openSseStream_ParsesActivityEvents`: simulate SSE line-by-line; verify `onEvent` called for each parsed event.
- `openSseStream_IgnoresMalformedLines`: malformed JSON line → `onEvent` not called; stream continues.
- `openSseStream_StopsOnAbortSignal`: abort → no further `onEvent` calls.

**`components/AttachmentChip.test.tsx`:**
- `renders_FileName_AndSize`.
- `clickRemove_CallsOnRemove_WithFile`.

**`components/QueryInput.test.tsx` (new/extended tests):**
- `selectValidImage_AddsChip`.
- `selectOversizedImage_ShowsError_DoesNotAddChip`.
- `selectUnsupportedMime_ShowsError`.
- `selectMoreThanFiveFiles_ShowsError`.
- `submit_WithFiles_CallsOnSubmitWithFilesArray`.
- `submit_WithFiles_ClearsChipsAfterSubmit`.

**`components/SessionConfigBar.test.tsx`:**
- `renders_CurrentConfig_InIdleState`.
- `clickEdit_OpensPopover`.
- `changeEffort_UpdatesSelection`.
- `saveConfig_CallsPatchSessionConfig`.
- `saveConfig_WhenProvider404_ShowsWarningBanner`.
- `disabled_True_PreventsSave`.

**`components/InfoPanel.test.tsx` (extended):**
- `renders_ToolCheckboxes_For_EachMcpTool`.
- `toggleTool_WhenSessionActive_CallsPatchSessionTools`.
- `toggleTool_OnError_RevertsToOriginalState`.
- `noSession_CheckboxesDisabled`.

### Integration tests

Integration tests exercise the Next.js Route Handlers with a mocked backend using **MSW** (Mock Service Worker) or `jest.mock('node-fetch')` within a Next.js test server.

**`app/api/chat/sessions/route.test.ts`:**
- `GET_WhenBackendOk_Returns200WithItems`.
- `POST_WhenBackendOk_Returns201WithDetail`.
- `POST_ForwardsApiKeyHeader`.
- `POST_WhenBackendError_Returns502`.

**`app/api/chat/sessions/[id]/messages/route.test.ts`:**
- `POST_ForwardsMultipartBody_Unmodified`: verify `Content-Type` boundary preserved.
- `POST_InjectsApiKeyHeader`.
- `POST_WhenBackend400_ForwardsBody`.

**`app/api/chat/sessions/[id]/stream/route.test.ts`:**
- `GET_Returns200_WithTextEventStream_ContentType`.
- `GET_PipesBackendStreamBody`.
- `GET_InjectsApiKeyHeader`.
- `GET_WhenBackend503_Returns502`.

**`app/api/chat/sessions/[id]/config/route.test.ts`:**
- `PATCH_WhenOk_Returns200Config`.
- `PATCH_WhenProvider404_ForwardsBody`.

**`app/api/chat/sessions/[id]/tools/route.test.ts`:**
- `PATCH_WhenOk_Returns200Enabled`.

### E2E tests (Playwright)

E2E tests live in `e2e/flows/` following the POM pattern in `rules/playwright-e2e.md`. All tests use `data-testid` selectors.

**New/updated Page Object Models:**
- `e2e/pages/demo.page.ts` — updated with new locators: `sessionConfigBar`, `configBarEdit`, `configProviderSelect`, `configModelInput`, `configEffort*`, `configSave`, `attachButton`, `fileInput`, `fileError`.
- `e2e/pages/sidebar.page.ts` — add `newSessionButton` locator.
- `e2e/pages/infoPanel.page.ts` — add `toolToggle(name)` helper.

**`e2e/flows/chat-session-lifecycle.spec.ts`:**

- **AC1** — `firstMessage_CreatesSession_ThenSendsMessage`:
  Given: `/demo` is open, no session active.
  When: user types "Hello" and submits.
  Then: `POST /api/chat/sessions` called (intercepted via Playwright route); `POST /api/chat/sessions/{id}/messages` called; assistant reply visible.

- **AC2** — `sseStream_RendersActivityCards`:
  Given: an active session.
  When: user sends a message that produces tool-call events.
  Then: at least one activity card is visible before the final answer appears.

- **AC3** — `clickSidebarSession_LoadsPreviousTurns`:
  Given: two sessions exist in the sidebar.
  When: user clicks the older session.
  Then: `GET /api/chat/sessions/{id}` called; previous turn content is visible in the thread.

- **AC4** — `newSessionButton_ClearsThread`:
  Given: an active session with messages.
  When: user clicks the `+` button (`data-testid="sidebar-new-session"`).
  Then: thread is cleared; `sessionId` state resets; subsequent message creates a new session.

- **AC5a** — `attachValidImage_SendsWithMessage`:
  Given: QueryInput with no files attached.
  When: user selects a PNG ≤10 MB and submits with text.
  Then: request body is multipart; attachment chip was shown; chip cleared after submit.

- **AC5b** — `attachOversizedImage_ShowsError_DoesNotSubmit`:
  Given: QueryInput.
  When: user selects a PNG > 10 MB.
  Then: `data-testid="file-error"` is visible; submit button remains active for text-only submission; no API call made.

- **AC5c** — `attachUnsupportedMime_ShowsError`:
  Given: QueryInput.
  When: user selects a `.exe` file.
  Then: inline error shown; file not added.

- **AC6** — `configBar_PatchesSessionConfig`:
  Given: active session; `SessionConfigBar` visible.
  When: user opens the config popover, changes effort to "High", clicks Save.
  Then: `PATCH /api/chat/sessions/{id}/config` called with `{ "effort": "High" }`; bar shows "High" effort badge.

- **AC7** — `toolToggle_PatchesSessionTools`:
  Given: active session; InfoPanel visible; `filesystem.read` tool checkbox checked.
  When: user unchecks `data-testid="tool-toggle-filesystem.read"`.
  Then: `PATCH /api/chat/sessions/{id}/tools` called with updated list; checkbox reflects new state.

- **AC8** — `noHardcodedHexValues_InNewComponents`:
  This is a static analysis check, not an interactive E2E test. See unit test note below.
  Implementation: a Jest test in `__tests__/design-tokens.test.ts` uses a regex scan of the new component source files to assert that no `#[0-9a-fA-F]{3,6}` or `rgb(` literals appear in the JSX/TSX.

**Security / negative tests:**

- `streamProxy_DoesNotExposeApiKey_InBrowserNetwork`: intercept all browser-initiated requests; assert none contain `X-Api-Key` header.
- `messages_Without_ApiKey_Env_Returns502`: when `BACKEND_API_KEY` env var is unset, proxy returns 502; page shows error state (not a 200 with empty body).

---

## 8. Out-of-scope risks

- **SSE reconnection on network drop:** if the SSE stream drops mid-turn, the current implementation shows an error state and requires manual retry. Auto-reconnect with `Last-Event-ID` replay is deferred to a future sprint when the external broker is added (per TASK0007 §8).
- **Token-based SSE via `EventSource`:** the backend supports `?token=` for `EventSource` clients. This spec deliberately does not use that path (uses `fetch` + `ReadableStream` instead) to avoid exposing the API key in URLs. If the backend drops `fetch`-compatible SSE headers (CORS, `Content-Type`), this approach will need revisiting.
- **Concurrent message submission:** the current design aborts the SSE stream on stop but does not prevent double-submit if the user somehow triggers `submit` twice before `isStreaming` is set. `isStreaming` guard mitigates this; a deduplication lock is not implemented.
- **Session config race condition:** if the user changes config while a message POST is in flight, the PATCH may arrive at the backend after the message has already been dispatched. The backend notes that config changes take effect on the next message; UI disables the config bar during streaming to prevent this.
- **`/tmp` file ephemeral storage:** files uploaded in attachments are lost on backend container restart. Users may see responses referencing files that no longer exist in follow-up messages. Deferred to Sprint 3+ shared-volume work (per TASK0007 §8).
