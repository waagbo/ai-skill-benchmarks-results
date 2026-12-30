import { defineConfig, devices } from '@playwright/test';

/** Timings depend on the machine being free, so they run alone, after the other tests. */
const timings = /performance\.spec\.ts/;
/** These ask the server only, so one browser is enough. */
const serverOnly = /parity\.spec\.ts/;

export default defineConfig({
  testDir: 'tests/e2e',
  fullyParallel: true,
  workers: 4,
  reporter: [['list']],
  use: { baseURL: 'http://localhost:5090', viewport: { width: 1280, height: 800 } },
  webServer: {
    command: 'npm start',
    url: 'http://localhost:5090',
    reuseExistingServer: true,
  },
  projects: [
    { name: 'chromium', use: devices['Desktop Chrome'], testIgnore: timings },
    { name: 'firefox', use: devices['Desktop Firefox'], testIgnore: [timings, serverOnly] },
    { name: 'webkit', use: devices['Desktop Safari'], testIgnore: [timings, serverOnly] },
    {
      name: 'performance',
      use: devices['Desktop Chrome'],
      testMatch: timings,
      fullyParallel: false,
      dependencies: ['chromium', 'firefox', 'webkit'],
    },
  ],
});
