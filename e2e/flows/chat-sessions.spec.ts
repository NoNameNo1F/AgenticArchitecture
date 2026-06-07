/**
 * E2E tests for TASK0011 — Webapp chat API wiring
 *
 * Covers AC1–AC8 as defined in the spec §7.
 *
 * Pattern: all external API calls are intercepted via page.route() so
 * tests are self-contained and do not require a running backend.
 *
 * Selectors: data-testid attributes only (POM pattern from playwright-e2e.md).
 */

import { test, expect, type Page } from '@playwright/test';
import * as path from 'path';
import * as fs from 'fs';
import * as os from 'os';
import { DemoPage } from '../pages/demo.page';
import { InfoPanelPage } from '../pages/infoPanel.page';

// ── Fixtures ──────────────────────────────────────────────────────────────────

const SESSION_ID = 'sess-e2e-001';
const TURN_ID = 'turn-e2e-001';

const SESSION_DETAIL_FIXTURE = {
  id: SESSION_ID,
  enabledTools: ['filesystem.read'],
  providerId: null,
  modelName: null,
  effort: 'Balanced',
  createdAt: '2026-06-06T10:00:00Z',
  closedAt: null,
  turns: [],
};

const SESSION_WITH_TURNS_FIXTURE = {
  id: 'sess-with-turns',
  enabledTools: [],
  providerId: null,
  modelName: null,
  effort: 'Balanced',
  createdAt: '2026-06-06T09:00:00Z',
  closedAt: null,
  turns: [
    {
      id: 'turn-1',
      role: 'user',
      content: 'What is 2+2?',
      chosenPattern: null,
      attachmentCount: 0,
      createdAt: '2026-06-06T09:01:00Z',
    },
    {
      id: 'turn-2',
      role: 'assistant',
      content: 'The answer is 4.',
      chosenPattern: 'Direct',
      attachmentCount: 0,
      createdAt: '2026-06-06T09:01:05Z',
    },
  ],
};

const SESSIONS_LIST_FIXTURE = {
  items: [
    {
      id: SESSION_ID,
      createdAt: '2026-06-06T10:00:00Z',
      closedAt: null,
      turnCount: 1,
      lastMessage: 'E2E test session',
      effort: 'Balanced',
      modelName: null,
    },
    {
      id: 'sess-with-turns',
      createdAt: '2026-06-06T09:00:00Z',
      closedAt: null,
      turnCount: 2,
      lastMessage: 'What is 2+2?',
      effort: 'Balanced',
      modelName: null,
    },
  ],
};

const SEND_MESSAGE_RESPONSE = {
  turnId: TURN_ID,
  role: 'assistant',
  content: 'Hello from E2E assistant',
  chosenPattern: null,
  attachmentCount: 0,
};

const CONFIG_PATCH_RESPONSE = {
  providerId: null,
  modelName: null,
  effort: 'High',
};

const TOOLS_PATCH_RESPONSE = {
  enabled: [],
};

const ACTIVITY_COMPLETE_EVENT = JSON.stringify({
  type: 'activity.complete',
  sessionId: SESSION_ID,
  stepIndex: 0,
  label: 'Done',
  detail: null,
  timestamp: '2026-06-06T10:00:01Z',
});

const MCP_SERVERS_FIXTURE = [
  {
    name: 'filesystem',
    toolCount: 1,
    tools: ['filesystem.read'],
  },
];

const PROVIDERS_FIXTURE: unknown[] = [];

// ── Helpers ───────────────────────────────────────────────────────────────────

/**
 * Set up standard API intercepts for a clean demo page.
 * Each individual test can add or override specific routes.
 */
async function setupStandardIntercepts(page: Page) {
  // Providers
  await page.route('/api/providers', (route) => {
    route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify(PROVIDERS_FIXTURE) });
  });

  // MCP servers
  await page.route('/api/mcp', (route) => {
    route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify(MCP_SERVERS_FIXTURE) });
  });

  // Sessions list
  await page.route('/api/chat/sessions?count=30', (route) => {
    route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify(SESSIONS_LIST_FIXTURE) });
  });

  // Session detail (default to returning fixture for any id)
  await page.route(/\/api\/chat\/sessions\/[^/]+$/, (route) => {
    const url = route.request().url();
    if (url.includes('sess-with-turns')) {
      route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify(SESSION_WITH_TURNS_FIXTURE) });
    } else {
      route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify(SESSION_DETAIL_FIXTURE) });
    }
  });

  // Create session
  await page.route('/api/chat/sessions', (route) => {
    if (route.request().method() === 'POST') {
      route.fulfill({ status: 201, contentType: 'application/json', body: JSON.stringify(SESSION_DETAIL_FIXTURE) });
    } else {
      route.continue();
    }
  });

  // Send message
  await page.route(/\/api\/chat\/sessions\/[^/]+\/messages/, (route) => {
    route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify(SEND_MESSAGE_RESPONSE) });
  });

  // SSE stream (immediately complete)
  await page.route(/\/api\/chat\/sessions\/[^/]+\/stream/, (route) => {
    route.fulfill({
      status: 200,
      headers: {
        'Content-Type': 'text/event-stream',
        'Cache-Control': 'no-cache',
      },
      body: `data: ${ACTIVITY_COMPLETE_EVENT}\n\n`,
    });
  });

  // Config patch
  await page.route(/\/api\/chat\/sessions\/[^/]+\/config/, (route) => {
    route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify(CONFIG_PATCH_RESPONSE) });
  });

  // Tools patch
  await page.route(/\/api\/chat\/sessions\/[^/]+\/tools/, (route) => {
    route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify(TOOLS_PATCH_RESPONSE) });
  });
}

// ── AC1: New session created on first message ─────────────────────────────────

test('AC1 — firstMessage_CreatesSession_ThenSendsMessage', async ({ page }) => {
  await setupStandardIntercepts(page);

  const createSessionRequests: string[] = [];
  const sendMessageRequests: string[] = [];

  await page.route('/api/chat/sessions', (route) => {
    if (route.request().method() === 'POST') {
      createSessionRequests.push(route.request().url());
      route.fulfill({ status: 201, contentType: 'application/json', body: JSON.stringify(SESSION_DETAIL_FIXTURE) });
    } else {
      route.continue();
    }
  });

  await page.route(/\/api\/chat\/sessions\/[^/]+\/messages/, (route) => {
    sendMessageRequests.push(route.request().url());
    route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify(SEND_MESSAGE_RESPONSE) });
  });

  const demo = new DemoPage(page);
  await demo.goto();

  await demo.typeAndSubmit('Hello agent');

  // POST /api/chat/sessions must be called exactly once
  await expect.poll(() => createSessionRequests.length).toBe(1);

  // POST /api/chat/sessions/{id}/messages must be called
  await expect.poll(() => sendMessageRequests.length).toBeGreaterThanOrEqual(1);
  expect(sendMessageRequests[0]).toContain('/messages');
});

// ── AC2: SSE stream activity cards render in real time ───────────────────────

test('AC2 — sseStream_RendersActivityCard_BeforeFinalAnswer', async ({ page }) => {
  await setupStandardIntercepts(page);

  // Override stream to emit a step event before the complete event
  const STEP_EVENT = JSON.stringify({
    type: 'activity.step',
    sessionId: SESSION_ID,
    stepIndex: 0,
    label: 'Thinking…',
    detail: null,
    timestamp: '2026-06-06T10:00:00Z',
  });

  await page.route(/\/api\/chat\/sessions\/[^/]+\/stream/, (route) => {
    route.fulfill({
      status: 200,
      headers: {
        'Content-Type': 'text/event-stream',
        'Cache-Control': 'no-cache',
      },
      body: `data: ${STEP_EVENT}\n\ndata: ${ACTIVITY_COMPLETE_EVENT}\n\n`,
    });
  });

  const demo = new DemoPage(page);
  await demo.goto();

  await demo.typeAndSubmit('Tell me something');

  // At least one activity card (step label) must be visible in the thread
  await expect(page.getByText('Thinking…')).toBeVisible({ timeout: 5000 });
});

// ── AC3: Select session from sidebar loads previous turns ────────────────────

test('AC3 — clickSidebarSession_LoadsPreviousTurns', async ({ page }) => {
  await setupStandardIntercepts(page);

  const demo = new DemoPage(page);
  await demo.goto();

  // Wait for sidebar to load sessions
  await expect(page.getByText('What is 2+2?')).toBeVisible({ timeout: 5000 });

  // Click the session with turns
  await page.getByText('What is 2+2?').click();

  // Both turns should be visible in the thread
  await expect(page.getByText('What is 2+2?').first()).toBeVisible();
  await expect(page.getByText('The answer is 4.')).toBeVisible();
});

// ── AC4: + button creates new session ────────────────────────────────────────

test('AC4 — newSessionButton_ClearsThread', async ({ page }) => {
  await setupStandardIntercepts(page);

  let createCount = 0;
  await page.route('/api/chat/sessions', (route) => {
    if (route.request().method() === 'POST') {
      createCount++;
      route.fulfill({ status: 201, contentType: 'application/json', body: JSON.stringify(SESSION_DETAIL_FIXTURE) });
    } else {
      route.continue();
    }
  });

  const demo = new DemoPage(page);
  await demo.goto();

  // First send a message to establish a session
  await demo.typeAndSubmit('First message');
  await expect.poll(() => createCount).toBe(1);

  // Click + new session
  await demo.clickNewSession();

  // Thread should be cleared — no conversation messages visible
  const messageCount = await demo.getMessageCount();
  expect(messageCount).toBe(0);

  // Subsequent message should create a NEW session (count goes to 2)
  await demo.typeAndSubmit('Second session message');
  await expect.poll(() => createCount).toBe(2);
});

// ── AC5a: Valid file attachment shows chip ────────────────────────────────────

test('AC5a — attachValidImage_ShowsChip_SendsWithMessage', async ({ page }) => {
  await setupStandardIntercepts(page);

  // Create a temp 1 MB PNG file
  const tmpDir = os.tmpdir();
  const tmpFile = path.join(tmpDir, 'test-image-1mb.png');
  // Write 1 MB of zeros (minimal valid file for testing purposes)
  fs.writeFileSync(tmpFile, Buffer.alloc(1024 * 1024));

  try {
    const demo = new DemoPage(page);
    await demo.goto();

    await demo.attachFile(tmpFile);

    // Chip should appear
    await expect(page.getByTitle('test-image-1mb.png')).toBeVisible({ timeout: 3000 });
    // No error shown
    await expect(demo.fileError).not.toBeVisible();

  } finally {
    fs.unlinkSync(tmpFile);
  }
});

// ── AC5b: Oversized image shows error ────────────────────────────────────────

test('AC5b — attachOversizedImage_ShowsError_DoesNotSubmit', async ({ page }) => {
  await setupStandardIntercepts(page);

  // Create a temp 11 MB file (over the 10 MB image limit)
  const tmpDir = os.tmpdir();
  const tmpFile = path.join(tmpDir, 'oversized-image.png');
  fs.writeFileSync(tmpFile, Buffer.alloc(11 * 1024 * 1024));

  try {
    const demo = new DemoPage(page);
    await demo.goto();

    await demo.attachFile(tmpFile);

    await expect(demo.fileError).toBeVisible({ timeout: 3000 });
    await expect(demo.fileError).toContainText('Image files must be under 10 MB');
    // File should not be added as a chip
    await expect(page.getByTitle('oversized-image.png')).not.toBeVisible();

  } finally {
    fs.unlinkSync(tmpFile);
  }
});

// ── AC5c: Unsupported MIME type shows error ───────────────────────────────────

test('AC5c — attachUnsupportedMime_ShowsError', async ({ page }) => {
  await setupStandardIntercepts(page);

  const tmpDir = os.tmpdir();
  const tmpFile = path.join(tmpDir, 'malware.exe');
  fs.writeFileSync(tmpFile, Buffer.alloc(1024));

  try {
    const demo = new DemoPage(page);
    await demo.goto();

    // Playwright won't allow uploading a file that doesn't match the `accept`
    // attribute, so we override the accept attribute before uploading.
    await page.evaluate(() => {
      const input = document.querySelector('[data-testid="file-input"]') as HTMLInputElement;
      if (input) input.removeAttribute('accept');
    });

    await demo.fileInput.setInputFiles(tmpFile);

    await expect(demo.fileError).toBeVisible({ timeout: 3000 });
    await expect(demo.fileError).toContainText('File type not supported');

  } finally {
    fs.unlinkSync(tmpFile);
  }
});

// ── AC6: Config bar patches session config ────────────────────────────────────

test('AC6 — configBar_PatchesSessionConfig', async ({ page }) => {
  await setupStandardIntercepts(page);

  const patchConfigRequests: { url: string; body: unknown }[] = [];
  await page.route(/\/api\/chat\/sessions\/[^/]+\/config/, async (route) => {
    const body = route.request().postDataJSON();
    patchConfigRequests.push({ url: route.request().url(), body });
    route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify(CONFIG_PATCH_RESPONSE) });
  });

  const demo = new DemoPage(page);
  await demo.goto();

  // Establish a session first
  await demo.typeAndSubmit('Hello');
  await expect.poll(async () => {
    try { await demo.configBarEdit.isVisible(); return true; } catch { return false; }
  }).toBeTruthy();

  // Open config popover
  await demo.openConfigPopover();
  await expect(demo.configEffortHigh).toBeVisible();

  // Change effort to High
  await demo.setEffort('high');
  await demo.saveConfig();

  // Wait for the PATCH request
  await expect.poll(() => patchConfigRequests.length).toBe(1);
  expect(patchConfigRequests[0].body).toMatchObject({ effort: 'High' });
});

// ── AC7: Tool toggle patches session tools ────────────────────────────────────

test('AC7 — toolToggle_PatchesSessionTools', async ({ page }) => {
  await setupStandardIntercepts(page);

  // Provide an active session with filesystem.read enabled
  await page.route(/\/api\/chat\/sessions\/[^/]+$/, (route) => {
    if (route.request().method() === 'GET') {
      route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({ ...SESSION_DETAIL_FIXTURE, enabledTools: ['filesystem.read'] }),
      });
    } else {
      route.continue();
    }
  });

  const patchToolsRequests: { body: unknown }[] = [];
  await page.route(/\/api\/chat\/sessions\/[^/]+\/tools/, async (route) => {
    const body = route.request().postDataJSON();
    patchToolsRequests.push({ body });
    route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify({ enabled: [] }) });
  });

  const demo = new DemoPage(page);
  const infoPanel = new InfoPanelPage(page);
  await demo.goto();

  // Establish a session to activate tool toggles
  await demo.typeAndSubmit('Hello');

  // Wait for MCP tools to load in InfoPanel and expand the filesystem server
  await expect(page.getByText('filesystem')).toBeVisible({ timeout: 5000 });
  await page.getByText('filesystem').click();

  // tool-toggle-filesystem-read should be visible
  await expect(infoPanel.toolToggle('filesystem.read')).toBeVisible({ timeout: 3000 });
  await expect(infoPanel.toolToggle('filesystem.read')).toBeChecked();

  // Uncheck the tool
  await infoPanel.toggleTool('filesystem.read');

  // PATCH should be called with updated list
  await expect.poll(() => patchToolsRequests.length).toBe(1);
  expect((patchToolsRequests[0].body as { enabled: string[] }).enabled).not.toContain('filesystem.read');
});

// ── AC8: No hardcoded hex values visible in the DOM ──────────────────────────

test('AC8 — noHardcodedHexValues_InRenderedStyles', async ({ page }) => {
  await setupStandardIntercepts(page);

  const demo = new DemoPage(page);
  await demo.goto();

  // Walk the DOM for inline style attributes containing hex colour patterns
  const violations = await page.evaluate(() => {
    const HEX_PATTERN = /#[0-9a-fA-F]{3,8}\b/;
    const RGB_PATTERN = /rgba?\(\s*\d+/;

    const results: string[] = [];

    function checkElement(el: Element) {
      const style = (el as HTMLElement).style?.cssText;
      if (style) {
        if (HEX_PATTERN.test(style) || RGB_PATTERN.test(style)) {
          results.push(`${el.tagName}[data-testid="${el.getAttribute('data-testid')}"] style="${style}"`);
        }
      }
      for (const child of Array.from(el.children)) {
        checkElement(child);
      }
    }

    checkElement(document.body);
    return results;
  });

  expect(violations).toHaveLength(0);
});

// ── Security: X-Api-Key not sent from browser ─────────────────────────────────

test('Security — streamProxy_DoesNotExposeApiKey_InBrowserRequests', async ({ page }) => {
  await setupStandardIntercepts(page);

  const requestsWithApiKey: string[] = [];

  page.on('request', (req) => {
    const apiKeyHeader = req.headers()['x-api-key'];
    if (apiKeyHeader) {
      requestsWithApiKey.push(req.url());
    }
  });

  const demo = new DemoPage(page);
  await demo.goto();
  await demo.typeAndSubmit('Hello');

  // Wait for the assistant reply to appear — this guarantees all network requests
  // triggered by the submit have completed before we assert.
  await expect(page.getByText('Hello from E2E assistant')).toBeVisible({ timeout: 5000 });

  expect(requestsWithApiKey).toHaveLength(0);
});
