// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { defineConfig, devices } from '@playwright/test'

import { e2eEnv } from './e2e/support/env'

// End-to-end tests of the admin panel against the whole system: the end-to-end environment (Sporeo.E2E.AppHost, with
// the external providers replaced by stubs) must already run – see e2e/README.md.
export default defineConfig({
  testDir: './e2e/specs',
  outputDir: './e2e/.results',
  globalSetup: './e2e/support/global-setup.ts',
  fullyParallel: true,
  // The whole system runs on one machine next to the browsers.
  workers: 2,
  forbidOnly: true,
  retries: 0,
  timeout: 60_000,
  // Background work (sync, geocoding) is awaited with expect.poll and its own, longer timeouts.
  expect: { timeout: 10_000 },
  reporter: [['list'], ['html', { outputFolder: './e2e/.report', open: 'never' }]],
  use: {
    baseURL: e2eEnv.webUrl,
    // The panel starts in English and does not remember the language, so the selectors use the English texts.
    locale: 'en-GB',
    timezoneId: 'UTC',
    trace: 'retain-on-failure',
    screenshot: 'only-on-failure',
  },
  projects: [
    {
      name: 'admin',
      use: { ...devices['Desktop Chrome'] },
    },
  ],
  // Only the web app is started here; it is reused when already running (npm run dev -- --mode e2e).
  webServer: {
    command: `npm run dev -- --mode e2e --port ${new URL(e2eEnv.webUrl).port} --strictPort`,
    url: e2eEnv.webUrl,
    reuseExistingServer: true,
    timeout: 60_000,
  },
})
