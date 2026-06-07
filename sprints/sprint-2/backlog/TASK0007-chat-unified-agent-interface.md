# TASK0007 — chat - Unified chat interface with rich input and live activity feed

**Agent:** agent-tech-lead (spec) → agent-ux-ui-designer (design) → agent-software-engineer → agent-security-auditor (gate) → agent-qa (gate)
**Sprint:** 2
**Status:** done
**Dependencies:** TASK0004 (MCP tool execution), TASK0005 (persistence), TASK0006 (auth)

## User Story

As a platform user,
I want a single chat-style interface where I can send text, images, and files to the agent and watch it work in real time,
So that I can understand what the agent is doing at every step and collaborate with it naturally.

## Acceptance Criteria

### Rich Input
- [ ] Input bar accepts: plain text, image attachments (PNG/JPG/WEBP, ≤ 10 MB), file attachments (PDF/CSV/TXT/JSON, ≤ 20 MB)
- [ ] Attached images and files are displayed as thumbnails/chips in the input bar before sending
- [ ] Server receives multipart/form-data; files stored server-side for the duration of the session
- [ ] Uploaded images are passed to the vision-capable LLM provider as base64 inline; files are read and chunked as text context
- [ ] Unsupported file types rejected at the boundary with a clear error message

### Dynamic Reasoning Pattern
- [ ] The user no longer selects a reasoning pattern manually
- [ ] On each request the LLM chooses from `[ChainOfThought, ReAct, PlanAndExecute, Reflection]` based on the query and attached context
- [ ] The chosen pattern is shown as a small badge on the assistant message after the response completes
- [ ] The pattern-selection prompt is configurable in `appsettings.json` under `Agent:PatternSelectionPrompt`

### Live Activity Feed (SSE stream)
- [ ] API streams `text/event-stream` for the duration of each agent turn
- [ ] Event types: `activity.start`, `activity.step`, `activity.tool_call`, `activity.tool_result`, `activity.complete`, `activity.error`
- [ ] Each event carries: `{ type, sessionId, stepIndex, label, detail, timestamp }`
- [ ] Frontend renders each event as an activity card in a side panel, in real time
- [ ] MCP tool calls show: server name, tool name, input args (truncated at 200 chars), result summary
- [ ] File read operations show: filename, bytes read, chunk index
- [ ] All activity events persisted to the session record for replay

### Session Configuration (Model, Provider, Effort)
- [ ] When starting a new session (or via a settings panel on an existing one), the user can select:
  - **Provider** — any registered and active LLM provider (e.g. Anthropic, OpenAI, Ollama, Gemini)
  - **Model** — model name within the chosen provider (free-text or pre-configured list per provider)
  - **Effort** — three tiers: `Low` (fast, cheap, simple tasks), `Balanced` (default), `High` (deep reasoning, multi-step planning, complex tasks)
- [ ] Selections stored on the `Session` entity: `provider_id`, `model_name`, `effort`
- [ ] The `Effort` level maps to agent behaviour:
  - `Low` → max 3 reasoning steps, prefer ChainOfThought
  - `Balanced` → max 10 steps, LLM chooses pattern
  - `High` → unlimited steps, prefer PlanAndExecute or Reflection, use extended thinking if provider supports it
- [ ] Provider/model/effort shown as a compact config bar above the message thread
- [ ] User can change provider/model/effort mid-session; change takes effect on the next message
- [ ] If the selected provider becomes unavailable, the session falls back to the platform default provider with a visible warning banner
- [ ] Default: platform default provider, default model for that provider, `Balanced` effort

### Tool Selector

- [ ] Before or during a conversation, the user can open a tool panel and toggle individual MCP tools on/off for that session
- [ ] Selected tools stored on the session entity; agent only routes to enabled tools
- [ ] Default: all registered and running MCP tools are enabled

### Unified Chat / Session View
- [ ] Query Agent page and Sessions page are merged into a single Chat page
- [ ] Left panel: conversation list (previous sessions, searchable, with status badges)
- [ ] Right panel: active conversation (message thread + activity feed side-by-side)
- [ ] New conversation starts with the `+` button in the left panel
- [ ] Continuing an existing session opens the full message history

## Out of Scope
- Voice input
- Agent-to-agent messaging
- File storage beyond the session lifecycle (files deleted on session close)
- Streaming to multiple simultaneous browser tabs for the same session
