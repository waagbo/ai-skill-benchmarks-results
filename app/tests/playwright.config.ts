import { defineConfig } from '@playwright/test';

export default defineConfig({
  testDir: 'e2e',
  outputDir: '../test-results',
  timeout: 90_000,
  expect: { timeout: 20_000 },
  // One at a time, so that the measurements of speed are not disturbed.
  workers: 1,
  reporter: [['list']],
  use: {
    baseURL: 'http://localhost:5090',
    viewport: { width: 1280, height: 790 },
    // The installed Google Chrome. Set PW_CHANNEL= to use the Chromium of Playwright.
    channel: process.env['PW_CHANNEL'] ?? 'chrome',
  },
  webServer: {
    command: 'npm start',
    cwd: '..',
    url: 'http://localhost:5090/data-table.js',
    reuseExistingServer: true,
  },
});
