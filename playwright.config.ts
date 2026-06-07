import { defineConfig, devices } from '@playwright/test';

/**
 * Playwright configuration for TASK0011 E2E tests.
 * Tests live in e2e/flows/.
 * The webapp must be running on localhost:3000 before E2E tests are run.
 *
 * Run locally: npx playwright test
 * Run with UI: npx playwright test --ui
 * Debug: PWDEBUG=1 npx playwright test
 */
export default defineConfig({
  testDir: './e2e/flows',
  fullyParallel: true,
  forbidOnly: !!process.env.CI,
  retries: process.env.CI ? 2 : 0,
  workers: process.env.CI ? 1 : undefined,
  reporter: [
    ['html', { outputFolder: 'playwright-report', open: 'never' }],
    ['list'],
  ],
  use: {
    baseURL: 'http://localhost:3000',
    trace: 'on-first-retry',
    screenshot: 'only-on-failure',
  },
  projects: [
    {
      name: 'chromium',
      use: { ...devices['Desktop Chrome'] },
    },
  ],
  // Automatically start the Next.js dev server before E2E tests if not already running
  webServer: {
    command: 'yarn --cwd webapp dev',
    url: 'http://localhost:3000',
    reuseExistingServer: !process.env.CI,
    timeout: 120_000,
  },
});
