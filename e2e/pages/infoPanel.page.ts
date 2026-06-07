/**
 * Page Object Model for the InfoPanel component within demo/page.tsx
 */

import { type Page, type Locator } from '@playwright/test';

export class InfoPanelPage {
  readonly page: Page;

  constructor(page: Page) {
    this.page = page;
  }

  /**
   * Get a tool toggle checkbox by tool name.
   * The data-testid uses kebab-cased tool name: tool-toggle-{kebab}.
   */
  toolToggle(toolName: string): Locator {
    const kebabName = toolName.replace(/[^a-zA-Z0-9]/g, '-');
    return this.page.getByTestId(`tool-toggle-${kebabName}`);
  }

  async isToolEnabled(toolName: string): Promise<boolean> {
    const checkbox = this.toolToggle(toolName) as Locator;
    return checkbox.isChecked();
  }

  async toggleTool(toolName: string): Promise<void> {
    const checkbox = this.toolToggle(toolName);
    await checkbox.click();
  }

  async isToolDisabled(toolName: string): Promise<boolean> {
    const checkbox = this.toolToggle(toolName);
    return checkbox.isDisabled();
  }
}
