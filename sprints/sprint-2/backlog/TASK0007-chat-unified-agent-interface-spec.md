# SPEC: TASK0007 — chat - Unified chat interface with rich input and live activity feed

**Owner:** agent-tech-lead
**Status:** Approved
**Related ADR:** (none)
**Linked task:** sprints/sprint-2/backlog/TASK0007-chat-unified-agent-interface.md

---

## 1. Context

This task merges the existing `/api/agent/query` and `/api/agent/sessions` surface into a unified `/api/chat/sessions` family. It adds multimodal input (images, files), dynamic reasoning pattern selection by the LLM, a real-time SSE activity feed, per-session tool filtering, and per-session model/provider/effort configuration.

Applicable constraints:
- All endpoints require Keycloak JWT Bearer authentication
- EF Core migrations append-only
- Unit test coverage ≥ 80% on changed files; auth/permission modules 100%
- Files stored ephemerally in `/tmp/session-{id}/`; not persisted across container restarts
- In-process `Channel<IAgentActivityEvent>` for SSE — no external broker in Sprint 2

---

## 2. Goals & Non-goals

**Goals:**
- Unified `/api/chat/sessions` endpoint family replacing `/api/agent/query` and `/api/agent/sessions`
- Multipart message upload: text + images (base64-inlined to LLM) + files (chunked as text context)
- Dynamic pattern classification via a lightweight pre-turn LLM call
- SSE stream per session with typed `IAgentActivityEvent` events
- Per-session tool allowlist (`PATCH /api/chat/sessions/{id}/tools`)
- Per-session model/provider/effort selection: user picks provider, model name, and effort tier (`Low | Balanced | High`); effort maps to step limits and pattern preferences
- Old endpoints return HTTP 301 to new routes for one sprint, then removed

**Non-goals:**
- Voice/audio input
- Multi-tab SSE (one active consumer per session in Sprint 2)
- Permanent file storage (files deleted on session close or restart)
- Agent-to-agent messaging

---

## 2.5 Solution Approach

### 2.5.1 Approach in plain language

A new `/api/chat` route group handles session lifecycle and message sending. Each message arrives as `multipart/form-data`; files are saved to `/tmp/session-{id}/` and their content injected into LLM context. Before the main agent turn a lightweight classifier prompt asks the LLM to choose a reasoning pattern; the choice is recorded on the turn. The agent publishes typed `IAgentActivityEvent` objects to an in-process `Channel<IAgentActivityEvent>` keyed by session ID; the SSE endpoint drains this channel and flushes events to the browser in real time. All events are also persisted for replay.

### 2.5.2 Alternatives considered

| Option | Why rejected |
|--------|--------------|
| SignalR instead of SSE | SSE is simpler, sufficient for server→client push only |
| Redis Pub/Sub for events | Adds infra dependency; in-process Channel sufficient for single-instance |
| Blob storage for uploaded files | Adds cost and complexity; files are transient and session-scoped |
| User selects reasoning pattern manually | LLM has better context; pattern shown post-hoc as a badge |
| Keep separate query and sessions pages | Unified chat is the expected UX pattern for agentic assistants |

### 2.5.3 Diagrams

**ER diagram — changed/new tables:**

```mermaid
erDiagram
    sessions {
        uuid id PK
        string user_id
        string[] enabled_tools
        timestamp created_at
        timestamp closed_at
    }
    session_turns {
        uuid id PK
        uuid session_id FK
        string role
        text content
        string chosen_pattern
        string[] attachment_paths
        timestamp created_at
    }
    activity_event_records {
        uuid id PK
        uuid session_id FK
        uuid turn_id FK
        string event_type
        int step_index
        string label
        text detail
        timestamp occurred_at
    }
    sessions ||--o{ session_turns : "has"
    session_turns ||--o{ activity_event_records : "generates"
```

**Full request/SSE sequence:**

```mermaid
sequenceDiagram
    participant B as Browser
    participant API as ASP.NET Core
    participant CF as ChatFacade
    participant PC as PatternClassifier
    participant AO as AgentOrchestrator
    participant EB as ActivityEventBus
    participant DB as PostgreSQL

    B->>API: GET /api/chat/sessions/{id}/stream (SSE)
    API->>EB: Subscribe(sessionId) → Channel reader
    B->>API: POST /api/chat/sessions/{id}/messages (multipart)
    API->>CF: SendMessageAsync(sessionId, text, files)
    CF->>DB: Persist session_turn (role=user)
    CF->>PC: ClassifyPatternAsync(query, context)
    PC->>AO: LLM classifier call
    AO-->>PC: "ReAct"
    CF->>AO: RunAsync(ReAct, query, enabledTools, context)
    loop Each agent step
        AO->>EB: Publish(activity.step | activity.tool_call | activity.tool_result)
        EB-->>API: Channel push
        API-->>B: SSE event flush
        AO->>DB: Persist activity_event_record
    end
    AO-->>CF: FinalAnswer
    CF->>DB: Persist session_turn (role=assistant, chosen_pattern=ReAct)
    CF->>EB: Publish(activity.complete)
    API-->>B: SSE activity.complete flush
    API-->>B: HTTP 200 (message response)
```

**Session state machine:**

```mermaid
stateDiagram-v2
    [*] --> Open : POST /api/chat/sessions
    Open --> Idle : created
    Idle --> Classifying : message received
    Classifying --> AgentRunning : pattern chosen
    AgentRunning --> Idle : turn complete
    AgentRunning --> Error : unhandled exception
    Error --> Idle : next message
    Idle --> Closed : DELETE /api/chat/sessions/{id}
    Closed --> [*]
```

### 2.5.4 Runtime walk-through

1. Browser opens `GET /api/chat/sessions/abc/stream` (Bearer JWT) → API authenticates, verifies ownership, creates `Channel<IAgentActivityEvent>` in `ActivityEventBus`, returns `text/event-stream`
2. Browser posts `POST /api/chat/sessions/abc/messages` multipart: `text="Analyse Q4 sales"`, `files[0]=sales.csv`
3. `ChatFacade` writes `sales.csv` to `/tmp/session-abc/sales.csv`, reads first 8 000 tokens as text context
4. `PatternClassifier` calls LLM with classifier prompt → `"ReAct"`
5. `AgentOrchestrator` runs ReAct loop; on each step publishes to `ActivityEventBus`
6. SSE endpoint drains channel, writes `data: {...}\n\n` to response stream
7. On `activity.complete`, channel closed; `POST` returns 200 with assistant message body

### 2.5.5 Failure modes

| Failure | Detection | Response |
|---------|-----------|----------|
| File exceeds size limit | Multipart binding | 400 `"File exceeds 20 MB limit"` |
| Unsupported MIME type | Content-Type check | 400 with allowed types listed |
| `/tmp` write fails | IOException | 500, `activity.error` event |
| Pattern classifier timeout | CancellationToken 5 s | Default to ReAct, log warning |
| SSE consumer disconnects mid-turn | CancellationToken on response | Turn continues; events persisted; replay available |
| Channel backpressure | BoundedChannel capacity 500 | Drop oldest, log warning |
| Session not found | DB lookup | 404 |
| Session owned by different user | Ownership check | 403 |

### 2.5.6 C3 component impact

- **Api**: new `/api/chat` route group, multipart binding, SSE middleware
- **Application**: new `ChatFacade`, `PatternClassifier`, `ActivityEventBus`
- **Domain**: `Session.EnabledTools string[]`, `Session.ProviderId`, `Session.ModelName`, `Session.Effort`, new `ActivityEventRecord` entity
- **Infrastructure**: EF Core migration, `ActivityEventRepository`

New C3 building blocks to document in component READMEs:
- `PatternClassifier` — selects reasoning pattern before each agent turn
- `ActivityEventBus` — in-process pub/sub keyed by session ID
- `ChatFacade` — orchestrates ingestion, classification, agent dispatch

---

## 3. Data model

```sql
-- sessions: add tool allowlist + model/provider/effort config
ALTER TABLE sessions ADD COLUMN enabled_tools TEXT[] NOT NULL DEFAULT '{}';
ALTER TABLE sessions ADD COLUMN provider_id UUID REFERENCES llm_providers(id) ON DELETE SET NULL;
ALTER TABLE sessions ADD COLUMN model_name VARCHAR(100);
ALTER TABLE sessions ADD COLUMN effort VARCHAR(10) NOT NULL DEFAULT 'Balanced'
    CHECK (effort IN ('Low', 'Balanced', 'High'));

-- session_turns: track pattern choice and attachments
ALTER TABLE session_turns ADD COLUMN chosen_pattern VARCHAR(30);
ALTER TABLE session_turns ADD COLUMN attachment_paths TEXT[] NOT NULL DEFAULT '{}';

-- new: activity event persistence
CREATE TABLE activity_event_records (
    id          UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    session_id  UUID NOT NULL REFERENCES sessions(id) ON DELETE CASCADE,
    turn_id     UUID REFERENCES session_turns(id) ON DELETE SET NULL,
    event_type  VARCHAR(40) NOT NULL,
    step_index  INT NOT NULL DEFAULT 0,
    label       TEXT NOT NULL,
    detail      TEXT,
    occurred_at TIMESTAMPTZ NOT NULL DEFAULT now()
);
CREATE INDEX idx_activity_session ON activity_event_records(session_id, occurred_at);
```

Authorization policies:
- `sessions`: read/write by owner (`user_id = sub claim`) or admin
- `session_turns`: inherits session policy
- `activity_event_records`: inherits session policy

---

## 4. API contracts

### POST /api/chat/sessions
- Auth: Bearer JWT
- Request:
  ```json
  {
    "enabledTools": ["filesystem.read"],
    "providerId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "modelName": "claude-opus-4-5",
    "effort": "Balanced"
  }
  ```
  All fields optional. Omitted fields default to: all tools enabled, platform default provider/model, `Balanced` effort.
- Response 201:
  ```json
  {
    "id": "...",
    "enabledTools": ["filesystem.read"],
    "providerId": "3fa85f64-...",
    "modelName": "claude-opus-4-5",
    "effort": "Balanced",
    "createdAt": "2026-06-05T10:00:00Z"
  }
  ```

### GET /api/chat/sessions
- Auth: Bearer JWT
- Response 200: `{ "items": [{ "id", "createdAt", "closedAt", "turnCount", "lastMessage", "effort", "modelName" }] }`

### GET /api/chat/sessions/{id}
- Auth: Bearer JWT; 403 if not owner or admin
- Response 200: full session object including `providerId`, `modelName`, `effort`, turns, and activity events

### DELETE /api/chat/sessions/{id}
- Auth: Bearer JWT; owner or admin
- Response 204; deletes `/tmp/session-{id}/`

### POST /api/chat/sessions/{id}/messages
- Auth: Bearer JWT
- Request: `Content-Type: multipart/form-data`
  - `text` (string, required)
  - `files[]` (binary, optional, ≤5 files, each ≤20 MB)
  - Allowed MIME: `image/png image/jpeg image/webp text/plain text/csv application/json application/pdf`
- Response 200: `{ "turnId", "role": "assistant", "content", "chosenPattern", "attachmentCount" }`
- Response 400: oversized / unsupported
- Response 403/404 as applicable

### PATCH /api/chat/sessions/{id}/config
- Auth: Bearer JWT; owner or admin
- Purpose: update provider, model, or effort mid-session (takes effect on next message)
- Request:
  ```json
  {
    "providerId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "modelName": "claude-opus-4-5",
    "effort": "High"
  }
  ```
  All fields optional; only supplied fields are updated.
- Response 200:
  ```json
  {
    "providerId": "3fa85f64-...",
    "modelName": "claude-opus-4-5",
    "effort": "High"
  }
  ```
- Response 400: unknown `effort` value
- Response 404: `providerId` not found or provider not active → falls back to platform default, returns warning in response body

### GET /api/chat/sessions/{id}/stream
- Auth: Bearer JWT (header or `?token=` query param for EventSource)
- Response: `Content-Type: text/event-stream`
- Event format: `data: {"type":"activity.tool_call","sessionId":"...","stepIndex":2,"label":"filesystem.read","detail":"...","timestamp":"..."}\n\n`
- Types: `activity.start | activity.step | activity.tool_call | activity.tool_result | activity.complete | activity.error`

### PATCH /api/chat/sessions/{id}/tools
- Auth: Bearer JWT; owner or admin
- Request: `{ "enabled": ["filesystem.read", "excalidraw.create_diagram"] }`
- Response 200: `{ "enabled": [...] }`

### Deprecated aliases (301 this sprint, removed next)
- `POST /api/agent/query` → `POST /api/chat/sessions`
- `GET /api/agent/sessions/{id}/history` → `GET /api/chat/sessions/{id}`
- `POST /api/agent/sessions/{id}/continue` → `POST /api/chat/sessions/{id}/messages`

---

## 5. UI contracts

Route: `/chat` (replaces `/query` and `/sessions`)

Components:
| Component | Props |
|-----------|-------|
| `ConversationList` | `sessions, selectedId, onSelect, onNew` |
| `ConversationSearch` | `onSearch` |
| `SessionConfigBar` | `providerId, modelName, effort, providers, onSave(config), disabled` |
| `MessageThread` | `turns, streaming` |
| `UserBubble` | `text, attachments: Attachment[]` |
| `AssistantBubble` | `text, chosenPattern, excalidrawUrl?` |
| `AttachmentChip` | `file: File, onRemove` |
| `RichInputBar` | `onSend(text, files), onOpenTools` |
| `ActivityFeed` | `events: ActivityEvent[], streaming` |
| `ActivityCard` | `event: ActivityEvent` |
| `ToolSelectorDrawer` | `tools, enabled, onApply` |

### SessionConfigBar

Compact bar rendered above `MessageThread`. Displays the active provider, model, and effort for the session. Opens an inline popover on click to allow changes mid-session.

```text
┌──────────────────────────────────────────────────────────┐
│ ⚡ Anthropic  │  claude-opus-4-5  │  Effort: Balanced  ✎ │
└──────────────────────────────────────────────────────────┘
```

- Provider selector: dropdown populated from `GET /api/agent/providers` (active only).
- Model input: free-text field or pre-configured list per provider; validated on save.
- Effort selector: segmented control — `Low | Balanced | High` with tooltips explaining step limits.
- On save: calls `PATCH /api/chat/sessions/{id}/config`; shows success toast or warning if provider unavailable.
- `disabled` prop: set to `true` while an agent turn is in progress (prevents mid-turn config change).
- Warning banner: if current provider becomes unavailable, bar turns amber and shows "Falling back to platform default".

Required states:
- `MessageThread`: loading (skeleton), empty ("Start a conversation"), error
- `ActivityFeed`: idle ("Waiting for activity…"), streaming (pulsing dot), error
- `ConversationList`: loading (skeleton), empty ("No conversations yet"), error
- `SessionConfigBar`: idle (shows current config), editing (popover open), saving (spinner), warning (provider unavailable)

---

## 6. Permissions matrix

| Action | Anon | Own session | Other user | Admin |
|--------|------|-------------|------------|-------|
| Create session | ❌ | ✅ | N/A | ✅ |
| List sessions | ❌ | ✅ (own only) | ❌ | ✅ |
| Read session | ❌ | ✅ | ❌ | ✅ |
| Send message | ❌ | ✅ | ❌ | ✅ |
| Subscribe SSE | ❌ | ✅ | ❌ | ✅ |
| Update tools | ❌ | ✅ | ❌ | ✅ |
| Update config (provider/model/effort) | ❌ | ✅ | ❌ | ✅ |
| Delete session | ❌ | ✅ | ❌ | ✅ |
| Replay events | ❌ | ✅ | ❌ | ✅ |

---

## 7. Test plan

**Unit tests:**
- `PatternClassifierTests`: each query type returns expected pattern; timeout defaults to ReAct; `High` effort forces PlanAndExecute; `Low` effort forces ChainOfThought
- `ActivityEventBusTests`: publish→subscribe delivers event; closed channel returns completed reader
- `ChatFacadeTests`: file saved to /tmp; content chunked; classifier called with effort-adjusted limits; orchestrator called with correct pattern and tools
- `FileValidatorTests`: unsupported MIME rejected; oversized file rejected; valid files accepted
- `SessionOwnershipTests`: owner passes; non-owner 403; admin passes
- `SessionConfigTests`: `Low` effort caps step limit at 3; `High` effort sets unlimited steps; unknown effort value rejected with 400; `Balanced` is the default when effort not supplied

**Integration tests:**
- `POST /api/chat/sessions` → 201, session in DB with default effort=Balanced
- `POST /api/chat/sessions` with `providerId`, `modelName`, `effort=High` → 201, all three fields persisted
- `POST .../messages` text only → 200, turn + chosen_pattern persisted
- `POST .../messages` with image → 200, image base64 in LLM context verified
- `POST .../messages` with CSV → 200, file chunks in system context
- `POST .../messages` 25 MB file → 400
- `PATCH .../config` with valid providerId → 200, provider_id + model_name + effort updated
- `PATCH .../config` with unknown providerId → 404 + fallback warning in body
- `PATCH .../config` with invalid effort value → 400
- `PATCH .../tools` → 200, enabled_tools updated in DB
- `GET .../stream` → 200 text/event-stream, activity events received in order
- `DELETE .../sessions/{id}` → 204, /tmp cleaned

**E2E (Playwright):**
- Authenticated user creates session, sends text query → assistant reply + activity feed steps visible
- Authenticated user attaches image → assistant describes image content
- Authenticated user attaches CSV → assistant references file data in answer
- User disables filesystem.read tool → agent does not call filesystem tools
- User changes effort to `High` mid-session → next turn uses extended step limit
- User selects a different provider/model from SessionConfigBar → config bar reflects new selection; next turn uses selected model
- Unauthenticated user navigates to /chat → redirected to login

**Security tests (negative):**
- Non-owner accesses another's session → 403
- Non-owner calls `PATCH .../config` on another's session → 403
- Unauthenticated SSE stream → 401
- File with path-traversal name (`../../etc/passwd`) → sanitised to safe filename, no directory escape
- MIME spoofing (zip renamed .csv) → rejected at content sniffing

---

## 8. Out-of-scope risks

- **Multi-tab SSE**: second subscriber misses events from turns started before it connected. Deferred to Sprint 3 with external broker.
- **/tmp on restart**: files lost on container restart. Acceptable for demo; production needs shared volume.
- **Pattern classifier latency**: adds ~200–500 ms per turn. If unacceptable, inline as first ReAct thought step.
- **activity_event_records growth**: long sessions generate many rows. No archival strategy yet.
