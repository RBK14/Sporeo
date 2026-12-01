// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { request } from '@playwright/test'

import { e2eEnv } from './env'
import { requestTokens } from './session'

// Fails the run at once, with the way out, when the end-to-end environment is not running: otherwise every test would
// time out on its own. The environment is started by hand (npm run e2e:env), because on Windows a process killed by
// the test runner leaves the containers of Aspire behind.
export default async function globalSetup() {
  const api = await request.newContext()

  try {
    const health = await api.get(`${e2eEnv.apiUrl}/health`).catch(() => null)
    if (!health?.ok()) {
      throw new Error(
        `The end-to-end environment does not answer at ${e2eEnv.apiUrl}/health. ` +
          'Start it with `npm run e2e:env` in another terminal and wait for "Distributed application started".',
      )
    }

    // Also checks the seeded administrator, the account almost every test signs in with.
    await requestTokens(api, e2eEnv.admin)
  } finally {
    await api.dispose()
  }
}
