import { defineConfig, devices } from '@playwright/test';

export default defineConfig({
  testDir: 'e2e',
  forbidOnly: true,
  reporter: 'line',
  use: {
    ...devices['Desktop Chrome'],
    viewport: { width: 1280, height: 900 },
    baseURL: 'http://localhost:5090',
  },
  // Tests run against the built site. Build first: npm run build.
  webServer: { command: 'npm start', url: 'http://localhost:5090/demo/html', reuseExistingServer: false },
  projects: [
    { name: 'behaviour', testIgnore: 'performance.spec.ts' },
    { name: 'perf', testMatch: 'performance.spec.ts', fullyParallel: false, workers: 1 },
  ],
});
