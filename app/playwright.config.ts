import { defineConfig } from '@playwright/test';

// The demo server reads DATA_TABLE_PORT too. Run `npm run build` first.
const address = `http://localhost:${process.env.DATA_TABLE_PORT ?? '5090'}`;

export default defineConfig({
  testDir: 'test/browser',
  reporter: 'line',
  // West of UTC, so that a date shifted by a time zone would show.
  use: { baseURL: address, timezoneId: 'America/Los_Angeles' },
  webServer: { command: 'npm start', url: address, reuseExistingServer: false },
});
