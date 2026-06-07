/**
 * Page Object Model for the SessionSidebar component within demo/page.tsx
 */

import { type Page, type Locator } from '@playwright/test';

export class SidebarPage {
  readonly page: Page;
  readonly newSessionButton: Locator;

  constructor(page: Page) {
    this.page = page;
    this.newSessionButton = page.getByTestId('sidebar-new-session');
  }

  /**
   * Click a session in the sidebar by its visible text content.
   */
  async clickSessionByText(text: string): Promise<void> {
    // Session buttons contain the lastMessage preview as text
    await this.page.locator('aside').getByText(text).click();
  }

  /**
   * Click a session by its position in the list (0-based).
   */
  async clickSessionByIndex(index: number): Promise<void> {
    const items = this.page.locator('[data-testid="session-list-item"]');
    await items.nth(index).click();
  }

  async getSessionCount(): Promise<number> {
    return this.page.locator('[data-testid="session-list-item"]').count();
  }

  async clickNewSession(): Promise<void> {
    await this.newSessionButton.click();
  }
}
