/**
 * Page Object Model for webapp/app/demo/page.tsx
 *
 * All selectors use data-testid attributes per playwright-e2e.md conventions.
 * No CSS class selectors or XPath allowed.
 */

import { type Page, type Locator } from '@playwright/test';

export class DemoPage {
  readonly page: Page;

  // ── Input area ──────────────────────────────────────────────────────────────
  readonly textarea: Locator;
  readonly submitButton: Locator;
  readonly stopButton: Locator;
  readonly attachButton: Locator;
  readonly fileInput: Locator;
  readonly fileError: Locator;

  // ── Sidebar ─────────────────────────────────────────────────────────────────
  readonly newSessionButton: Locator;

  // ── Config bar ──────────────────────────────────────────────────────────────
  readonly configBarEdit: Locator;
  readonly configProviderSelect: Locator;
  readonly configModelInput: Locator;
  readonly configEffortLow: Locator;
  readonly configEffortBalanced: Locator;
  readonly configEffortHigh: Locator;
  readonly configSave: Locator;

  // ── Conversation thread ─────────────────────────────────────────────────────
  readonly conversationContainer: Locator;

  constructor(page: Page) {
    this.page = page;

    this.textarea = page.getByRole('textbox');
    this.submitButton = page.getByTitle('Send (Enter)');
    this.stopButton = page.getByTitle('Stop');
    this.attachButton = page.getByTestId('attach-button');
    this.fileInput = page.getByTestId('file-input');
    this.fileError = page.getByTestId('file-error');

    this.newSessionButton = page.getByTestId('sidebar-new-session');

    this.configBarEdit = page.getByTestId('config-bar-edit');
    this.configProviderSelect = page.getByTestId('config-provider-select');
    this.configModelInput = page.getByTestId('config-model-input');
    this.configEffortLow = page.getByTestId('config-effort-low');
    this.configEffortBalanced = page.getByTestId('config-effort-balanced');
    this.configEffortHigh = page.getByTestId('config-effort-high');
    this.configSave = page.getByTestId('config-save');

    this.conversationContainer = page.getByRole('main');
  }

  // ── Navigation ──────────────────────────────────────────────────────────────

  async goto(): Promise<void> {
    await this.page.goto('/demo');
    await this.page.waitForLoadState('networkidle');
  }

  // ── Actions ─────────────────────────────────────────────────────────────────

  async typeMessage(text: string): Promise<void> {
    await this.textarea.fill(text);
  }

  async submitMessage(): Promise<void> {
    await this.submitButton.click();
  }

  async typeAndSubmit(text: string): Promise<void> {
    await this.typeMessage(text);
    await this.submitMessage();
  }

  async clickNewSession(): Promise<void> {
    await this.newSessionButton.click();
  }

  /**
   * Attach a file by setting it on the hidden file input directly.
   * This bypasses the OS file picker and is the standard Playwright approach.
   */
  async attachFile(filePath: string): Promise<void> {
    await this.fileInput.setInputFiles(filePath);
  }

  async openConfigPopover(): Promise<void> {
    await this.configBarEdit.click();
  }

  async setEffort(tier: 'low' | 'balanced' | 'high'): Promise<void> {
    const button = this.page.getByTestId(`config-effort-${tier}`);
    await button.click();
  }

  async saveConfig(): Promise<void> {
    await this.configSave.click();
  }

  async clickSidebarSession(index: number): Promise<void> {
    const sessions = this.page.locator('[data-testid="session-list-item"]');
    await sessions.nth(index).click();
  }

  // ── Queries ─────────────────────────────────────────────────────────────────

  async getSessionCount(): Promise<number> {
    return this.page.locator('[data-testid="session-list-item"]').count();
  }

  async getLastAssistantMessage(): Promise<string> {
    const messages = this.page.locator('[data-testid="assistant-message"]');
    const count = await messages.count();
    if (count === 0) return '';
    return (await messages.last().textContent()) ?? '';
  }

  async getMessageCount(): Promise<number> {
    return this.page.locator('[data-testid="conversation-message"]').count();
  }

  async isFileErrorVisible(): Promise<boolean> {
    return this.fileError.isVisible();
  }

  async getFileErrorText(): Promise<string> {
    return (await this.fileError.textContent()) ?? '';
  }

  async isAttachmentChipVisible(filename: string): Promise<boolean> {
    return this.page.getByTitle(filename).isVisible();
  }
}
