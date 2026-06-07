/**
 * Unit tests for webapp/lib/api.ts
 *
 * Strategy: mock global.fetch for each test; verify URL, method, body, and
 * return value. No network calls are made.
 */

import {
  listSessions,
  createSession,
  getSessionDetail,
  sendMessage,
  patchSessionConfig,
  patchSessionTools,
  getProviders,
  openSseStream,
  ApiError,
} from '@/lib/api';
import type {
  ChatSessionSummary,
  ChatSessionDetail,
  SendMessageResponse,
  SessionConfigResponse,
  ToolsUpdateResponse,
  ProviderResult,
  ActivityEvent,
} from '@/lib/types';

// ── Helpers ──────────────────────────────────────────────────────────────────

function mockFetch(status: number, body: unknown, headers: Record<string, string> = {}): jest.Mock {
  const mock = jest.fn().mockResolvedValue({
    ok: status >= 200 && status < 300,
    status,
    headers: new Headers(headers),
    json: jest.fn().mockResolvedValue(body),
    text: jest.fn().mockResolvedValue(JSON.stringify(body)),
    body: null,
  });
  global.fetch = mock;
  return mock;
}

function mockFetchStream(chunks: string[]): jest.Mock {
  const encoder = new TextEncoder();
  let chunkIndex = 0;

  const readable = new ReadableStream({
    pull(controller) {
      if (chunkIndex < chunks.length) {
        controller.enqueue(encoder.encode(chunks[chunkIndex++]));
      } else {
        controller.close();
      }
    },
  });

  const mock = jest.fn().mockResolvedValue({
    ok: true,
    status: 200,
    body: readable,
    json: jest.fn(),
    text: jest.fn(),
  });
  global.fetch = mock;
  return mock;
}

// ── Fixtures ─────────────────────────────────────────────────────────────────

const SESSION_SUMMARY: ChatSessionSummary = {
  id: 'sess-1',
  createdAt: '2026-06-06T10:00:00Z',
  closedAt: null,
  turnCount: 2,
  lastMessage: 'Hello',
  effort: 'Balanced',
  modelName: 'claude-opus-4-5',
};

const SESSION_DETAIL: ChatSessionDetail = {
  id: 'sess-1',
  enabledTools: ['filesystem.read'],
  providerId: 'provider-1',
  modelName: 'claude-opus-4-5',
  effort: 'Balanced',
  createdAt: '2026-06-06T10:00:00Z',
  closedAt: null,
  turns: [],
};

const SEND_MESSAGE_RESPONSE: SendMessageResponse = {
  turnId: 'turn-1',
  role: 'assistant',
  content: 'Hello back!',
  chosenPattern: 'ReAct',
  attachmentCount: 0,
};

const CONFIG_RESPONSE: SessionConfigResponse = {
  providerId: 'provider-1',
  modelName: 'claude-opus-4-5',
  effort: 'High',
};

const TOOLS_RESPONSE: ToolsUpdateResponse = {
  enabled: ['filesystem.read', 'web.search'],
};

const PROVIDER: ProviderResult = {
  id: 'provider-1',
  name: 'Anthropic',
  providerType: 'Anthropic',
  modelId: 'claude-opus-4-5',
  apiKeyMasked: 'sk-****',
  baseUrl: null,
  isActive: true,
  isDefault: true,
  createdAt: '2026-01-01T00:00:00Z',
  updatedAt: '2026-01-01T00:00:00Z',
};

// ── listSessions ─────────────────────────────────────────────────────────────

describe('listSessions', () => {
  it('listSessions_WhenOk_ReturnsSummaryArray', async () => {
    mockFetch(200, { items: [SESSION_SUMMARY] });

    const result = await listSessions();

    expect(result).toEqual([SESSION_SUMMARY]);
    expect(global.fetch).toHaveBeenCalledWith(
      '/api/chat/sessions?count=20',
      expect.objectContaining({ cache: 'no-store' }),
    );
  });

  it('listSessions_WithCustomCount_UsesCountParam', async () => {
    mockFetch(200, { items: [] });

    await listSessions(50);

    expect(global.fetch).toHaveBeenCalledWith(
      '/api/chat/sessions?count=50',
      expect.anything(),
    );
  });

  it('listSessions_WhenBackendError_ThrowsApiError', async () => {
    mockFetch(500, { error: 'Internal Server Error' });

    await expect(listSessions()).rejects.toThrow(ApiError);
  });

  it('listSessions_WhenBackendError_ThrowsWithCorrectStatus', async () => {
    mockFetch(500, { error: 'Internal Server Error' });

    try {
      await listSessions();
      fail('Expected ApiError to be thrown');
    } catch (err) {
      expect(err).toBeInstanceOf(ApiError);
      expect((err as ApiError).status).toBe(500);
    }
  });

  it('listSessions_WhenItemsMissing_ReturnsEmptyArray', async () => {
    mockFetch(200, {});

    const result = await listSessions();

    expect(result).toEqual([]);
  });
});

// ── createSession ─────────────────────────────────────────────────────────────

describe('createSession', () => {
  it('createSession_WhenOk_ReturnsDetail', async () => {
    mockFetch(201, SESSION_DETAIL);

    const result = await createSession();

    expect(result).toEqual(SESSION_DETAIL);
  });

  it('createSession_WithAllFields_SendsCorrectBody', async () => {
    mockFetch(201, SESSION_DETAIL);

    await createSession({
      enabledTools: ['filesystem.read'],
      providerId: 'provider-1',
      modelName: 'claude-opus-4-5',
      effort: 'High',
    });

    const [url, options] = (global.fetch as jest.Mock).mock.calls[0];
    expect(url).toBe('/api/chat/sessions');
    expect(options.method).toBe('POST');
    const parsedBody = JSON.parse(options.body as string);
    expect(parsedBody).toEqual({
      enabledTools: ['filesystem.read'],
      providerId: 'provider-1',
      modelName: 'claude-opus-4-5',
      effort: 'High',
    });
  });

  it('createSession_WithEmptyRequest_SendsEmptyJson', async () => {
    mockFetch(201, SESSION_DETAIL);

    await createSession({});

    const [, options] = (global.fetch as jest.Mock).mock.calls[0];
    expect(options.headers['Content-Type']).toBe('application/json');
    expect(JSON.parse(options.body as string)).toEqual({});
  });

  it('createSession_WhenBackendError_ThrowsApiError', async () => {
    mockFetch(400, { error: 'Bad Request' });

    await expect(createSession()).rejects.toThrow(ApiError);
  });
});

// ── getSessionDetail ──────────────────────────────────────────────────────────

describe('getSessionDetail', () => {
  it('getSessionDetail_WhenOk_ReturnsDetail', async () => {
    mockFetch(200, SESSION_DETAIL);

    const result = await getSessionDetail('sess-1');

    expect(result).toEqual(SESSION_DETAIL);
    expect(global.fetch).toHaveBeenCalledWith(
      '/api/chat/sessions/sess-1',
      expect.anything(),
    );
  });

  it('getSessionDetail_When404_ReturnsNull', async () => {
    mockFetch(404, { error: 'Not found' });

    const result = await getSessionDetail('not-exist');

    expect(result).toBeNull();
  });

  it('getSessionDetail_WhenOtherError_ThrowsApiError', async () => {
    mockFetch(500, { error: 'Server error' });

    await expect(getSessionDetail('sess-1')).rejects.toThrow(ApiError);
  });
});

// ── sendMessage ───────────────────────────────────────────────────────────────

describe('sendMessage', () => {
  it('sendMessage_TextOnly_SendsFormDataWithTextField', async () => {
    mockFetch(200, SEND_MESSAGE_RESPONSE);

    await sendMessage('sess-1', 'Hello world');

    const [url, options] = (global.fetch as jest.Mock).mock.calls[0];
    expect(url).toBe('/api/chat/sessions/sess-1/messages');
    expect(options.method).toBe('POST');
    expect(options.body).toBeInstanceOf(FormData);

    const form = options.body as FormData;
    expect(form.get('text')).toBe('Hello world');
  });

  it('sendMessage_TextOnly_DoesNotAppendFilesField', async () => {
    mockFetch(200, SEND_MESSAGE_RESPONSE);

    await sendMessage('sess-1', 'Text only');

    const form = (global.fetch as jest.Mock).mock.calls[0][1].body as FormData;
    // files[] should not be present
    expect(form.get('files[]')).toBeNull();
  });

  it('sendMessage_WithFiles_SendsMultipartWithFileBlobs', async () => {
    mockFetch(200, SEND_MESSAGE_RESPONSE);

    const file1 = new File(['content1'], 'doc.pdf', { type: 'application/pdf' });
    const file2 = new File(['content2'], 'image.png', { type: 'image/png' });

    await sendMessage('sess-1', 'Analyse this', [file1, file2]);

    const form = (global.fetch as jest.Mock).mock.calls[0][1].body as FormData;
    expect(form.get('text')).toBe('Analyse this');
    const allFiles = form.getAll('files[]');
    expect(allFiles).toHaveLength(2);
    expect((allFiles[0] as File).name).toBe('doc.pdf');
    expect((allFiles[1] as File).name).toBe('image.png');
  });

  it('sendMessage_WhenOk_ReturnsResponse', async () => {
    mockFetch(200, SEND_MESSAGE_RESPONSE);

    const result = await sendMessage('sess-1', 'Hello');

    expect(result).toEqual(SEND_MESSAGE_RESPONSE);
  });

  it('sendMessage_WhenBackendError_ThrowsApiError', async () => {
    mockFetch(400, { error: 'File too large' });

    await expect(sendMessage('sess-1', 'Hi')).rejects.toThrow(ApiError);
  });
});

// ── patchSessionConfig ────────────────────────────────────────────────────────

describe('patchSessionConfig', () => {
  it('patchSessionConfig_WhenOk_ReturnsConfig', async () => {
    mockFetch(200, CONFIG_RESPONSE);

    const result = await patchSessionConfig('sess-1', { effort: 'High' });

    expect(result).toEqual(CONFIG_RESPONSE);
  });

  it('patchSessionConfig_SendsCorrectBodyAndMethod', async () => {
    mockFetch(200, CONFIG_RESPONSE);

    await patchSessionConfig('sess-1', { effort: 'Low', modelName: 'claude-3-5-sonnet' });

    const [url, options] = (global.fetch as jest.Mock).mock.calls[0];
    expect(url).toBe('/api/chat/sessions/sess-1/config');
    expect(options.method).toBe('PATCH');
    const body = JSON.parse(options.body as string);
    expect(body).toEqual({ effort: 'Low', modelName: 'claude-3-5-sonnet' });
  });

  it('patchSessionConfig_WhenProviderNotFound_ThrowsApiErrorWith404', async () => {
    mockFetch(404, { error: 'Provider not found' });

    try {
      await patchSessionConfig('sess-1', { providerId: 'bad-provider' });
      fail('Expected ApiError to be thrown');
    } catch (err) {
      expect(err).toBeInstanceOf(ApiError);
      expect((err as ApiError).status).toBe(404);
    }
  });
});

// ── patchSessionTools ─────────────────────────────────────────────────────────

describe('patchSessionTools', () => {
  it('patchSessionTools_WhenOk_ReturnsEnabled', async () => {
    mockFetch(200, TOOLS_RESPONSE);

    const result = await patchSessionTools('sess-1', ['filesystem.read', 'web.search']);

    expect(result).toEqual(TOOLS_RESPONSE);
  });

  it('patchSessionTools_SendsEnabledArray', async () => {
    mockFetch(200, TOOLS_RESPONSE);

    await patchSessionTools('sess-1', ['filesystem.read']);

    const [url, options] = (global.fetch as jest.Mock).mock.calls[0];
    expect(url).toBe('/api/chat/sessions/sess-1/tools');
    expect(options.method).toBe('PATCH');
    const body = JSON.parse(options.body as string);
    expect(body).toEqual({ enabled: ['filesystem.read'] });
  });

  it('patchSessionTools_WhenBackendError_ThrowsApiError', async () => {
    mockFetch(400, { error: 'Bad request' });

    await expect(patchSessionTools('sess-1', [])).rejects.toThrow(ApiError);
  });
});

// ── getProviders ──────────────────────────────────────────────────────────────

describe('getProviders', () => {
  it('getProviders_WhenOk_ReturnsProviderArray', async () => {
    mockFetch(200, [PROVIDER]);

    const result = await getProviders();

    expect(result).toEqual([PROVIDER]);
    expect(global.fetch).toHaveBeenCalledWith('/api/providers', expect.anything());
  });

  it('getProviders_WhenBackendError_ThrowsApiError', async () => {
    mockFetch(500, {});

    await expect(getProviders()).rejects.toThrow(ApiError);
  });
});

// ── openSseStream ─────────────────────────────────────────────────────────────

describe('openSseStream', () => {
  it('openSseStream_ParsesActivityEvents_CallsOnEventForEach', async () => {
    const event1: ActivityEvent = {
      type: 'activity.step',
      sessionId: 'sess-1',
      stepIndex: 0,
      label: 'Thinking',
      detail: null,
      timestamp: '2026-06-06T10:00:00Z',
    };
    const completeEvent: ActivityEvent = {
      type: 'activity.complete',
      sessionId: 'sess-1',
      stepIndex: 1,
      label: 'Done',
      detail: null,
      timestamp: '2026-06-06T10:00:01Z',
    };

    const chunks = [
      `data: ${JSON.stringify(event1)}\n`,
      `data: ${JSON.stringify(completeEvent)}\n`,
    ];
    mockFetchStream(chunks);

    const onEvent = jest.fn();
    const controller = new AbortController();

    await openSseStream('sess-1', onEvent, controller.signal);

    expect(onEvent).toHaveBeenCalledTimes(2);
    expect(onEvent).toHaveBeenNthCalledWith(1, event1);
    expect(onEvent).toHaveBeenNthCalledWith(2, completeEvent);
  });

  it('openSseStream_IgnoresMalformedJsonLines_StreamContinues', async () => {
    const validEvent: ActivityEvent = {
      type: 'activity.complete',
      sessionId: 'sess-1',
      stepIndex: 1,
      label: 'Done',
      detail: null,
      timestamp: '2026-06-06T10:00:01Z',
    };

    const chunks = [
      'data: {not valid json}\n',
      `data: ${JSON.stringify(validEvent)}\n`,
    ];
    mockFetchStream(chunks);

    const onEvent = jest.fn();
    const controller = new AbortController();

    await openSseStream('sess-1', onEvent, controller.signal);

    // Malformed line skipped; valid event fires
    expect(onEvent).toHaveBeenCalledTimes(1);
    expect(onEvent).toHaveBeenCalledWith(validEvent);
  });

  it('openSseStream_IgnoresLinesWithoutDataPrefix', async () => {
    const validEvent: ActivityEvent = {
      type: 'activity.complete',
      sessionId: 'sess-1',
      stepIndex: 0,
      label: 'Done',
      detail: null,
      timestamp: '2026-06-06T10:00:00Z',
    };

    const chunks = [
      'comment: this is ignored\n',
      ': heartbeat\n',
      `data: ${JSON.stringify(validEvent)}\n`,
    ];
    mockFetchStream(chunks);

    const onEvent = jest.fn();
    const controller = new AbortController();

    await openSseStream('sess-1', onEvent, controller.signal);

    expect(onEvent).toHaveBeenCalledTimes(1);
  });

  it('openSseStream_WhenBackendNonOk_ThrowsApiError', async () => {
    global.fetch = jest.fn().mockResolvedValue({
      ok: false,
      status: 502,
      body: null,
    });

    const onEvent = jest.fn();
    const controller = new AbortController();

    await expect(openSseStream('sess-1', onEvent, controller.signal)).rejects.toThrow(ApiError);
  });

  it('openSseStream_StopsAfterActivityComplete_DoesNotCallOnEventAgain', async () => {
    const completeEvent: ActivityEvent = {
      type: 'activity.complete',
      sessionId: 'sess-1',
      stepIndex: 0,
      label: 'Done',
      detail: null,
      timestamp: '2026-06-06T10:00:00Z',
    };
    const afterComplete: ActivityEvent = {
      type: 'activity.step',
      sessionId: 'sess-1',
      stepIndex: 1,
      label: 'Late event',
      detail: null,
      timestamp: '2026-06-06T10:00:02Z',
    };

    // Both events in same chunk to test early return
    const combined = `data: ${JSON.stringify(completeEvent)}\ndata: ${JSON.stringify(afterComplete)}\n`;
    mockFetchStream([combined]);

    const onEvent = jest.fn();
    const controller = new AbortController();

    await openSseStream('sess-1', onEvent, controller.signal);

    // Only the complete event should fire; stream exits immediately after
    expect(onEvent).toHaveBeenCalledTimes(1);
    expect(onEvent).toHaveBeenCalledWith(completeEvent);
  });
});

// ── ApiError class ────────────────────────────────────────────────────────────

describe('ApiError', () => {
  it('ApiError_ConstructsWithStatusAndMessage', () => {
    const err = new ApiError(404, 'Not Found');

    expect(err.status).toBe(404);
    expect(err.message).toBe('Not Found');
    expect(err.name).toBe('ApiError');
    expect(err).toBeInstanceOf(Error);
  });

  it('ApiError_CanCarryBody', () => {
    const body = { error: 'Provider not found' };
    const err = new ApiError(404, 'Not Found', body);

    expect(err.body).toEqual(body);
  });
});
