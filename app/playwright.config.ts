import { defineConfig } from '@playwright/test';

export default defineConfig({
  testDir: 'tests/e2e',
  // The performance limits are measured, so one test at a time.
  workers: 1,
  timeout: 60_000,
  reporter: 'list',
  use: { baseURL: 'http://localhost:5090', viewport: { width: 1280, height: 800 } },
  webServer: { command: 'npm start', url: 'http://localhost:5090/data-table.js', reuseExistingServer: true },
});
