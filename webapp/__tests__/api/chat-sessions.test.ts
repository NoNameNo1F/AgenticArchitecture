/**
 * Integration tests for Next.js Route Handlers under
 * app/api/chat/sessions/**
 *
 * Strategy: mock global.fetch to simulate the backend (upstream). Import the
 * route handler modules directly and call the exported GET/POST/PATCH
 * functions with a synthetic NextRequest. Assert that:
 *   1. The proxy injects X-Api-Key into the upstream call.
 *   2. The proxy returns the correct status and body to the browser.
 *   3. X-Api-Key is NOT included in the response headers sent to the browser.
 *
 * Note: Next.js NextRequest/NextResponse require a Node.js environment. We
 * use jest-environment-jsdom but override with a thin polyfill approach since
 * the route handlers only use the Request/Response globals from the Fetch API,
 * which are available in jsdom.
 */

import { NextRequest } from 'next/server';

// ── Environment setup ─────────────────────────────────────────────────────────

const TEST_API_KEY = 'test-backend-key';
const TEST_BACKEND = 'http://test-backend:8080';

beforeAll(() => {
  process.env.BACKEND_URL = TEST_BACKEND;
  process.env.BACKEND_API_KEY = TEST_API_KEY;
});

afterAll(() => {
  delete process.env.BACKEND_URL;
  delete process.env.BACKEND_API_KEY;
});

// ── Helpers ───────────────────────────────────────────────────────────────────

function mockBackend(status: number, body: unknown): jest.Mock {
  const mock = jest.fn().mockResolvedValue({
    ok: status >= 200 && status < 300,
    status,
    headers: new Headers({ 'content-type': 'application/json' }),
    json: jest.fn().mockResolvedValue(body),
    text: jest.fn().mockResolvedValue(JSON.stringify(body)),
    body: null,
  });
  global.fetch = mock;
  return mock;
}

function mockBackendStream(readable: ReadableStream): jest.Mock {
  const mock = jest.fn().mockResolvedValue({
    ok: true,
    status: 200,
    headers: new Headers({ 'content-type': 'text/event-stream' }),
    body: readable,
    json: jest.fn(),
    text: jest.fn(),
  });
  global.fetch = mock;
  return mock;
}

function makeNextRequest(
  url: string,
  init: { method?: string; body?: BodyInit | null; headers?: HeadersInit } = {},
): NextRequest {
  // eslint-disable-next-line @typescript-eslint/no-explicit-any
  return new NextRequest(url, init as any);
}

function capturedUpstreamRequest(): Request {
  return (global.fetch as jest.Mock).mock.calls[0][0] as Request;
}

function capturedUpstreamOptions(): RequestInit {
  return (global.fetch as jest.Mock).mock.calls[0][1] as RequestInit;
}

// ── Sessions list/create ──────────────────────────────────────────────────────

describe('GET /api/chat/sessions', () => {
  // Re-require the module each test so env vars take effect
  let GET: (req: NextRequest) => Promise<Response>;

  beforeEach(() => {
    jest.resetModules();
  });

  it('GET_WhenBackendOk_Returns200WithItems', async () => {
    mockBackend(200, { items: [{ id: 'sess-1' }] });
    jest.resetModules();
    const mod = await import('@/app/api/chat/sessions/route');
    GET = mod.GET;

    const req = makeNextRequest(`${TEST_BACKEND}/api/chat/sessions?count=20`);
    const res = await GET(req);

    expect(res.status).toBe(200);
    const data = await res.json();
    expect(data.items).toEqual([{ id: 'sess-1' }]);
  });

  it('GET_ForwardsApiKeyHeader_ToBackend', async () => {
    mockBackend(200, { items: [] });
    jest.resetModules();
    const mod = await import('@/app/api/chat/sessions/route');
    GET = mod.GET;

    const req = makeNextRequest('http://localhost:3000/api/chat/sessions?count=20');
    await GET(req);

    const [, options] = (global.fetch as jest.Mock).mock.calls[0];
    expect((options as RequestInit).headers).toMatchObject({ 'X-Api-Key': TEST_API_KEY });
  });

  it('GET_WhenBackendError_ReturnsErrorStatus', async () => {
    mockBackend(503, { error: 'Service unavailable' });
    jest.resetModules();
    const mod = await import('@/app/api/chat/sessions/route');
    GET = mod.GET;

    const req = makeNextRequest('http://localhost:3000/api/chat/sessions');
    const res = await GET(req);

    expect(res.status).toBe(503);
  });

  it('GET_WhenBackendUnreachable_Returns502', async () => {
    global.fetch = jest.fn().mockRejectedValue(new TypeError('fetch failed'));
    jest.resetModules();
    const mod = await import('@/app/api/chat/sessions/route');
    GET = mod.GET;

    const req = makeNextRequest('http://localhost:3000/api/chat/sessions');
    const res = await GET(req);

    expect(res.status).toBe(502);
  });

  it('GET_DoesNotExposeApiKey_InResponseHeaders', async () => {
    mockBackend(200, { items: [] });
    jest.resetModules();
    const mod = await import('@/app/api/chat/sessions/route');
    GET = mod.GET;

    const req = makeNextRequest('http://localhost:3000/api/chat/sessions');
    const res = await GET(req);

    // X-Api-Key must never appear in response headers sent to the browser
    expect(res.headers.get('X-Api-Key')).toBeNull();
  });
});

describe('POST /api/chat/sessions', () => {
  let POST: (req: NextRequest) => Promise<Response>;

  beforeEach(() => {
    jest.resetModules();
  });

  it('POST_WhenBackendOk_Returns201WithDetail', async () => {
    const detail = { id: 'sess-new', effort: 'Balanced', enabledTools: [] };
    mockBackend(201, detail);
    jest.resetModules();
    const mod = await import('@/app/api/chat/sessions/route');
    POST = mod.POST;

    const req = makeNextRequest('http://localhost:3000/api/chat/sessions', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({}),
    });
    const res = await POST(req);

    expect(res.status).toBe(201);
    const body = await res.json();
    expect(body.id).toBe('sess-new');
  });

  it('POST_ForwardsApiKeyHeader_ToBackend', async () => {
    mockBackend(201, { id: 'sess-new' });
    jest.resetModules();
    const mod = await import('@/app/api/chat/sessions/route');
    POST = mod.POST;

    const req = makeNextRequest('http://localhost:3000/api/chat/sessions', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({}),
    });
    await POST(req);

    const [, options] = (global.fetch as jest.Mock).mock.calls[0];
    expect((options as RequestInit).headers).toMatchObject({ 'X-Api-Key': TEST_API_KEY });
  });

  it('POST_WhenBackendError_Returns502', async () => {
    global.fetch = jest.fn().mockRejectedValue(new TypeError('Network error'));
    jest.resetModules();
    const mod = await import('@/app/api/chat/sessions/route');
    POST = mod.POST;

    const req = makeNextRequest('http://localhost:3000/api/chat/sessions', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({}),
    });
    const res = await POST(req);

    expect(res.status).toBe(502);
  });
});

// ── Session detail ────────────────────────────────────────────────────────────

describe('GET /api/chat/sessions/[id]', () => {
  let GET: (req: NextRequest, ctx: { params: { id: string } }) => Promise<Response>;

  beforeEach(() => {
    jest.resetModules();
  });

  it('GET_WhenBackendOk_Returns200WithDetail', async () => {
    const detail = { id: 'sess-1', turns: [], effort: 'Balanced' };
    mockBackend(200, detail);
    jest.resetModules();
    const mod = await import('@/app/api/chat/sessions/[id]/route');
    GET = mod.GET;

    const req = makeNextRequest('http://localhost:3000/api/chat/sessions/sess-1');
    const res = await GET(req, { params: { id: 'sess-1' } });

    expect(res.status).toBe(200);
    const body = await res.json();
    expect(body.id).toBe('sess-1');
  });

  it('GET_WhenBackend404_Returns404', async () => {
    mockBackend(404, { error: 'Not found' });
    jest.resetModules();
    const mod = await import('@/app/api/chat/sessions/[id]/route');
    GET = mod.GET;

    const req = makeNextRequest('http://localhost:3000/api/chat/sessions/bad-id');
    const res = await GET(req, { params: { id: 'bad-id' } });

    expect(res.status).toBe(404);
  });

  it('GET_WhenBackend403_Returns403', async () => {
    mockBackend(403, { error: 'Forbidden' });
    jest.resetModules();
    const mod = await import('@/app/api/chat/sessions/[id]/route');
    GET = mod.GET;

    const req = makeNextRequest('http://localhost:3000/api/chat/sessions/forbidden');
    const res = await GET(req, { params: { id: 'forbidden' } });

    expect(res.status).toBe(403);
  });

  it('GET_ForwardsApiKeyHeader_ToBackend', async () => {
    mockBackend(200, { id: 'sess-1', turns: [] });
    jest.resetModules();
    const mod = await import('@/app/api/chat/sessions/[id]/route');
    GET = mod.GET;

    const req = makeNextRequest('http://localhost:3000/api/chat/sessions/sess-1');
    await GET(req, { params: { id: 'sess-1' } });

    const [, options] = (global.fetch as jest.Mock).mock.calls[0];
    expect((options as RequestInit).headers).toMatchObject({ 'X-Api-Key': TEST_API_KEY });
  });
});

// ── Messages ──────────────────────────────────────────────────────────────────

describe('POST /api/chat/sessions/[id]/messages', () => {
  let POST: (req: NextRequest, ctx: { params: { id: string } }) => Promise<Response>;

  beforeEach(() => {
    jest.resetModules();
  });

  it('POST_WhenBackendOk_Returns200WithTurn', async () => {
    const turn = { turnId: 'turn-1', role: 'assistant', content: 'Hi', chosenPattern: null, attachmentCount: 0 };
    mockBackend(200, turn);
    jest.resetModules();
    const mod = await import('@/app/api/chat/sessions/[id]/messages/route');
    POST = mod.POST;

    const form = new FormData();
    form.append('text', 'Hello');
    const req = makeNextRequest('http://localhost:3000/api/chat/sessions/sess-1/messages', {
      method: 'POST',
      body: form,
    });
    const res = await POST(req, { params: { id: 'sess-1' } });

    expect(res.status).toBe(200);
    const body = await res.json();
    expect(body.turnId).toBe('turn-1');
  });

  it('POST_InjectsApiKeyHeader_ToBackend', async () => {
    mockBackend(200, { turnId: 't1' });
    jest.resetModules();
    const mod = await import('@/app/api/chat/sessions/[id]/messages/route');
    POST = mod.POST;

    const form = new FormData();
    form.append('text', 'Test');
    const req = makeNextRequest('http://localhost:3000/api/chat/sessions/sess-1/messages', {
      method: 'POST',
      body: form,
    });
    await POST(req, { params: { id: 'sess-1' } });

    const [, options] = (global.fetch as jest.Mock).mock.calls[0];
    expect((options as RequestInit).headers).toMatchObject({ 'X-Api-Key': TEST_API_KEY });
  });

  it('POST_ForwardsContentType_IncludingMultipartBoundary', async () => {
    mockBackend(200, { turnId: 't1' });
    jest.resetModules();
    const mod = await import('@/app/api/chat/sessions/[id]/messages/route');
    POST = mod.POST;

    const boundary = '----formdata-abc123';
    const multipartBody = `--${boundary}\r\nContent-Disposition: form-data; name="text"\r\n\r\nHello\r\n--${boundary}--`;
    const req = makeNextRequest('http://localhost:3000/api/chat/sessions/sess-1/messages', {
      method: 'POST',
      headers: { 'Content-Type': `multipart/form-data; boundary=${boundary}` },
      body: multipartBody,
    });
    await POST(req, { params: { id: 'sess-1' } });

    const [, options] = (global.fetch as jest.Mock).mock.calls[0];
    const forwardedContentType = ((options as RequestInit).headers as Record<string, string>)['Content-Type'];
    expect(forwardedContentType).toContain('multipart/form-data');
    expect(forwardedContentType).toContain(boundary);
  });

  it('POST_WhenBackend400_ForwardsErrorBody', async () => {
    mockBackend(400, { error: 'File too large' });
    jest.resetModules();
    const mod = await import('@/app/api/chat/sessions/[id]/messages/route');
    POST = mod.POST;

    const form = new FormData();
    form.append('text', 'Hi');
    const req = makeNextRequest('http://localhost:3000/api/chat/sessions/sess-1/messages', {
      method: 'POST',
      body: form,
    });
    const res = await POST(req, { params: { id: 'sess-1' } });

    expect(res.status).toBe(400);
    const body = await res.json();
    expect(body.error).toBe('File too large');
  });

  it('POST_WhenBackendUnreachable_Returns502', async () => {
    global.fetch = jest.fn().mockRejectedValue(new TypeError('fetch failed'));
    jest.resetModules();
    const mod = await import('@/app/api/chat/sessions/[id]/messages/route');
    POST = mod.POST;

    const form = new FormData();
    form.append('text', 'Hi');
    const req = makeNextRequest('http://localhost:3000/api/chat/sessions/sess-1/messages', {
      method: 'POST',
      body: form,
    });
    const res = await POST(req, { params: { id: 'sess-1' } });

    expect(res.status).toBe(502);
  });
});

// ── Stream ────────────────────────────────────────────────────────────────────

describe('GET /api/chat/sessions/[id]/stream', () => {
  let GET: (req: NextRequest, ctx: { params: { id: string } }) => Promise<Response>;

  beforeEach(() => {
    jest.resetModules();
  });

  it('GET_Returns200_WithTextEventStreamContentType', async () => {
    const encoder = new TextEncoder();
    const stream = new ReadableStream({
      start(controller) {
        controller.enqueue(encoder.encode('data: {}\n'));
        controller.close();
      },
    });
    mockBackendStream(stream);
    jest.resetModules();
    const mod = await import('@/app/api/chat/sessions/[id]/stream/route');
    GET = mod.GET;

    const req = makeNextRequest('http://localhost:3000/api/chat/sessions/sess-1/stream');
    const res = await GET(req, { params: { id: 'sess-1' } });

    expect(res.status).toBe(200);
    expect(res.headers.get('Content-Type')).toBe('text/event-stream');
  });

  it('GET_InjectsApiKeyHeader_ToBackend', async () => {
    const stream = new ReadableStream({ start(c) { c.close(); } });
    mockBackendStream(stream);
    jest.resetModules();
    const mod = await import('@/app/api/chat/sessions/[id]/stream/route');
    GET = mod.GET;

    const req = makeNextRequest('http://localhost:3000/api/chat/sessions/sess-1/stream');
    await GET(req, { params: { id: 'sess-1' } });

    const [, options] = (global.fetch as jest.Mock).mock.calls[0];
    expect((options as RequestInit).headers).toMatchObject({ 'X-Api-Key': TEST_API_KEY });
  });

  it('GET_WhenBackend503_Returns502', async () => {
    global.fetch = jest.fn().mockResolvedValue({
      ok: false,
      status: 503,
      body: null,
    });
    jest.resetModules();
    const mod = await import('@/app/api/chat/sessions/[id]/stream/route');
    GET = mod.GET;

    const req = makeNextRequest('http://localhost:3000/api/chat/sessions/sess-1/stream');
    const res = await GET(req, { params: { id: 'sess-1' } });

    expect(res.status).toBe(502);
  });

  it('GET_WhenBackendUnreachable_Returns502', async () => {
    global.fetch = jest.fn().mockRejectedValue(new TypeError('fetch failed'));
    jest.resetModules();
    const mod = await import('@/app/api/chat/sessions/[id]/stream/route');
    GET = mod.GET;

    const req = makeNextRequest('http://localhost:3000/api/chat/sessions/sess-1/stream');
    const res = await GET(req, { params: { id: 'sess-1' } });

    expect(res.status).toBe(502);
  });

  it('GET_StreamResponse_HasNoCacheHeader', async () => {
    const stream = new ReadableStream({ start(c) { c.close(); } });
    mockBackendStream(stream);
    jest.resetModules();
    const mod = await import('@/app/api/chat/sessions/[id]/stream/route');
    GET = mod.GET;

    const req = makeNextRequest('http://localhost:3000/api/chat/sessions/sess-1/stream');
    const res = await GET(req, { params: { id: 'sess-1' } });

    expect(res.headers.get('Cache-Control')).toBe('no-cache');
    expect(res.headers.get('X-Accel-Buffering')).toBe('no');
  });

  it('GET_DoesNotExposeApiKey_InResponseHeaders', async () => {
    const stream = new ReadableStream({ start(c) { c.close(); } });
    mockBackendStream(stream);
    jest.resetModules();
    const mod = await import('@/app/api/chat/sessions/[id]/stream/route');
    GET = mod.GET;

    const req = makeNextRequest('http://localhost:3000/api/chat/sessions/sess-1/stream');
    const res = await GET(req, { params: { id: 'sess-1' } });

    expect(res.headers.get('X-Api-Key')).toBeNull();
  });
});

// ── Config ────────────────────────────────────────────────────────────────────

describe('PATCH /api/chat/sessions/[id]/config', () => {
  let PATCH: (req: NextRequest, ctx: { params: { id: string } }) => Promise<Response>;

  beforeEach(() => {
    jest.resetModules();
  });

  it('PATCH_WhenOk_Returns200Config', async () => {
    const configResponse = { providerId: 'p-1', modelName: 'model', effort: 'High' };
    mockBackend(200, configResponse);
    jest.resetModules();
    const mod = await import('@/app/api/chat/sessions/[id]/config/route');
    PATCH = mod.PATCH;

    const req = makeNextRequest('http://localhost:3000/api/chat/sessions/sess-1/config', {
      method: 'PATCH',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ effort: 'High' }),
    });
    const res = await PATCH(req, { params: { id: 'sess-1' } });

    expect(res.status).toBe(200);
    const body = await res.json();
    expect(body.effort).toBe('High');
  });

  it('PATCH_WhenProvider404_ForwardsBody', async () => {
    mockBackend(404, { error: 'Provider not found' });
    jest.resetModules();
    const mod = await import('@/app/api/chat/sessions/[id]/config/route');
    PATCH = mod.PATCH;

    const req = makeNextRequest('http://localhost:3000/api/chat/sessions/sess-1/config', {
      method: 'PATCH',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ providerId: 'bad-provider' }),
    });
    const res = await PATCH(req, { params: { id: 'sess-1' } });

    expect(res.status).toBe(404);
    const body = await res.json();
    expect(body.error).toBe('Provider not found');
  });

  it('PATCH_InjectsApiKeyHeader_ToBackend', async () => {
    mockBackend(200, { effort: 'Low' });
    jest.resetModules();
    const mod = await import('@/app/api/chat/sessions/[id]/config/route');
    PATCH = mod.PATCH;

    const req = makeNextRequest('http://localhost:3000/api/chat/sessions/sess-1/config', {
      method: 'PATCH',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ effort: 'Low' }),
    });
    await PATCH(req, { params: { id: 'sess-1' } });

    const [, options] = (global.fetch as jest.Mock).mock.calls[0];
    expect((options as RequestInit).headers).toMatchObject({ 'X-Api-Key': TEST_API_KEY });
  });
});

// ── Tools ─────────────────────────────────────────────────────────────────────

describe('PATCH /api/chat/sessions/[id]/tools', () => {
  let PATCH: (req: NextRequest, ctx: { params: { id: string } }) => Promise<Response>;

  beforeEach(() => {
    jest.resetModules();
  });

  it('PATCH_WhenOk_Returns200Enabled', async () => {
    const toolsResponse = { enabled: ['filesystem.read'] };
    mockBackend(200, toolsResponse);
    jest.resetModules();
    const mod = await import('@/app/api/chat/sessions/[id]/tools/route');
    PATCH = mod.PATCH;

    const req = makeNextRequest('http://localhost:3000/api/chat/sessions/sess-1/tools', {
      method: 'PATCH',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ enabled: ['filesystem.read'] }),
    });
    const res = await PATCH(req, { params: { id: 'sess-1' } });

    expect(res.status).toBe(200);
    const body = await res.json();
    expect(body.enabled).toEqual(['filesystem.read']);
  });

  it('PATCH_InjectsApiKeyHeader_ToBackend', async () => {
    mockBackend(200, { enabled: [] });
    jest.resetModules();
    const mod = await import('@/app/api/chat/sessions/[id]/tools/route');
    PATCH = mod.PATCH;

    const req = makeNextRequest('http://localhost:3000/api/chat/sessions/sess-1/tools', {
      method: 'PATCH',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ enabled: [] }),
    });
    await PATCH(req, { params: { id: 'sess-1' } });

    const [, options] = (global.fetch as jest.Mock).mock.calls[0];
    expect((options as RequestInit).headers).toMatchObject({ 'X-Api-Key': TEST_API_KEY });
  });

  it('PATCH_WhenBackend400_ForwardsStatus', async () => {
    mockBackend(400, { error: 'Invalid tools' });
    jest.resetModules();
    const mod = await import('@/app/api/chat/sessions/[id]/tools/route');
    PATCH = mod.PATCH;

    const req = makeNextRequest('http://localhost:3000/api/chat/sessions/sess-1/tools', {
      method: 'PATCH',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ enabled: ['bad-tool'] }),
    });
    const res = await PATCH(req, { params: { id: 'sess-1' } });

    expect(res.status).toBe(400);
  });
});

// ── Security: X-Api-Key never exposed to browser ─────────────────────────────

describe('Security: X-Api-Key not present in any response headers', () => {
  it('sessions_GET_DoesNotLeakApiKey', async () => {
    mockBackend(200, { items: [] });
    jest.resetModules();
    const { GET } = await import('@/app/api/chat/sessions/route');

    const req = makeNextRequest('http://localhost:3000/api/chat/sessions');
    const res = await GET(req);

    expect(res.headers.get('X-Api-Key')).toBeNull();
    expect(res.headers.get('x-api-key')).toBeNull();
  });

  it('sessions_POST_DoesNotLeakApiKey', async () => {
    mockBackend(201, { id: 'sess-new' });
    jest.resetModules();
    const { POST } = await import('@/app/api/chat/sessions/route');

    const req = makeNextRequest('http://localhost:3000/api/chat/sessions', {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({}),
    });
    const res = await POST(req);

    expect(res.headers.get('X-Api-Key')).toBeNull();
  });
});
