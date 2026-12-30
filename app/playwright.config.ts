import { defineConfig, devices } from '@playwright/test';

export default defineConfig({
  testDir: 'tests/e2e',
  globalSetup: './tests/e2e/global-setup.ts',
  fullyParallel: true,
  forbidOnly: !!process.env.CI,
  reporter: 'line',
  use: { baseURL: 'http://localhost:5090' },
  projects: [
    { name: 'chromium', use: { ...devices['Desktop Chrome'] }, testIgnore: /performance/ },
    { name: 'firefox', use: { ...devices['Desktop Firefox'] }, testIgnore: /performance/ },
    { name: 'webkit', use: { ...devices['Desktop Safari'] }, testIgnore: /performance/ },
    // Timed one at a time, after the others, so that they do not compete for the machine.
    { name: 'performance', use: { ...devices['Desktop Chrome'] }, testMatch: /performance/, fullyParallel: false, dependencies: ['chromium', 'firefox', 'webkit'] },
  ],
  // NO_SERVER=1 skips the demo site, for the component tests alone, which need only the built module.
  webServer: process.env.NO_SERVER ? undefined : {
    command: 'npm start',
    url: 'http://localhost:5090/data-table.js',
    reuseExistingServer: !process.env.CI,
    timeout: 120_000,
  },
});
