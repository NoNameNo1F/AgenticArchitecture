import type {
  ChatSessionSummary,
  ChatSessionDetail,
  CreateSessionRequest,
  SendMessageResponse,
  SessionConfig,
  SessionConfigResponse,
  ToolsUpdateResponse,
  ActivityEvent,
  ProviderResult,
  McpServerInfo,
  AddProviderRequest,
  AddMcpServerRequest,
} from './types';

// ── Error type ───────────────────────────────────────────────────────────────

export class ApiError extends Error {
  constructor(
    public readonly status: number,
    message: string,
    public readonly body?: unknown,
  ) {
    super(message);
    this.name = 'ApiError';
  }
}

async function expectOk(res: Response): Promise<Response> {
  if (!res.ok) {
    let body: unknown;
    try { body = await res.json(); } catch { body = undefined; }
    throw new ApiError(res.status, `HTTP ${res.status}`, body);
  }
  return res;
}

// ── Sessions ─────────────────────────────────────────────────────────────────

export async function listSessions(count = 20): Promise<ChatSessionSummary[]> {
  const res = await fetch(`/api/chat/sessions?count=${count}`, { cache: 'no-store' });
  await expectOk(res);
  const data = await res.json() as { items: ChatSessionSummary[] };
  return data.items ?? [];
}

export async function createSession(req: CreateSessionRequest = {}): Promise<ChatSessionDetail> {
  const res = await fetch('/api/chat/sessions', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(req),
    cache: 'no-store',
  });
  await expectOk(res);
  return res.json() as Promise<ChatSessionDetail>;
}

export async function getSessionDetail(id: string): Promise<ChatSessionDetail | null> {
  const res = await fetch(`/api/chat/sessions/${id}`, { cache: 'no-store' });
  if (res.status === 404) return null;
  await expectOk(res);
  return res.json() as Promise<ChatSessionDetail>;
}

// ── Messages ─────────────────────────────────────────────────────────────────

export async function sendMessage(
  sessionId: string,
  text: string,
  files?: File[],
): Promise<SendMessageResponse> {
  const form = new FormData();
  form.append('text', text);
  if (files) {
    for (const file of files) {
      form.append('files[]', file);
    }
  }

  const res = await fetch(`/api/chat/sessions/${sessionId}/messages`, {
    method: 'POST',
    body: form,
    cache: 'no-store',
  });
  await expectOk(res);
  return res.json() as Promise<SendMessageResponse>;
}

// ── SSE stream ────────────────────────────────────────────────────────────────

/**
 * Opens an SSE stream for the given session and calls `onEvent` for each
 * parsed ActivityEvent. Resolves when `activity.complete` is received or
 * the stream ends. Rejects on error or unexpected stream close.
 */
export async function openSseStream(
  sessionId: string,
  onEvent: (event: ActivityEvent) => void,
  signal: AbortSignal,
): Promise<void> {
  const res = await fetch(`/api/chat/sessions/${sessionId}/stream`, {
    method: 'GET',
    cache: 'no-store',
    signal,
  });

  if (!res.ok || !res.body) {
    throw new ApiError(res.status, `SSE stream failed: ${res.status}`);
  }

  const reader = res.body.getReader();
  const decoder = new TextDecoder();
  let buffer = '';

  try {
    while (true) {
      const { done, value } = await reader.read();
      if (done) break;

      buffer += decoder.decode(value, { stream: true });
      const lines = buffer.split('\n');
      buffer = lines.pop() ?? '';

      for (const line of lines) {
        if (!line.startsWith('data: ')) continue;
        const payload = line.slice(6).trim();
        if (!payload) continue;
        try {
          const event: ActivityEvent = JSON.parse(payload);
          onEvent(event);
          if (event.type === 'activity.complete' || event.type === 'activity.error') {
            return;
          }
        } catch {
          // malformed JSON — skip line
        }
      }
    }
  } finally {
    reader.releaseLock();
  }
}

// ── Config & Tools ────────────────────────────────────────────────────────────

export async function patchSessionConfig(
  sessionId: string,
  config: SessionConfig,
): Promise<SessionConfigResponse> {
  const res = await fetch(`/api/chat/sessions/${sessionId}/config`, {
    method: 'PATCH',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(config),
    cache: 'no-store',
  });
  await expectOk(res);
  return res.json() as Promise<SessionConfigResponse>;
}

export async function patchSessionTools(
  sessionId: string,
  enabled: string[],
): Promise<ToolsUpdateResponse> {
  const res = await fetch(`/api/chat/sessions/${sessionId}/tools`, {
    method: 'PATCH',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ enabled }),
    cache: 'no-store',
  });
  await expectOk(res);
  return res.json() as Promise<ToolsUpdateResponse>;
}

// ── Providers ────────────────────────────────────────────────────────────────

export async function getProviders(): Promise<ProviderResult[]> {
  const res = await fetch('/api/providers', { cache: 'no-store' });
  await expectOk(res);
  return res.json() as Promise<ProviderResult[]>;
}

export async function addProvider(req: AddProviderRequest): Promise<ProviderResult> {
  const res = await fetch('/api/providers', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(req),
    cache: 'no-store',
  });
  await expectOk(res);
  return res.json() as Promise<ProviderResult>;
}

export async function setDefaultProvider(id: string): Promise<void> {
  const res = await fetch(`/api/providers/${id}/set-default`, {
    method: 'POST',
    cache: 'no-store',
  });
  await expectOk(res);
}

export async function deleteProvider(id: string): Promise<void> {
  const res = await fetch(`/api/providers/${id}`, {
    method: 'DELETE',
    cache: 'no-store',
  });
  await expectOk(res);
}

// ── MCP Servers ──────────────────────────────────────────────────────────────

export async function getMcpServers(): Promise<McpServerInfo[]> {
  const res = await fetch('/api/mcp', { cache: 'no-store' });
  await expectOk(res);
  return res.json() as Promise<McpServerInfo[]>;
}

export async function addMcpServer(req: AddMcpServerRequest): Promise<McpServerInfo> {
  const res = await fetch('/api/mcp', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(req),
    cache: 'no-store',
  });
  await expectOk(res);
  return res.json() as Promise<McpServerInfo>;
}

export async function deleteMcpServer(name: string): Promise<void> {
  const res = await fetch(`/api/mcp/${encodeURIComponent(name)}`, {
    method: 'DELETE',
    cache: 'no-store',
  });
  await expectOk(res);
}
