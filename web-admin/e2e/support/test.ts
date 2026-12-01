// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { test as base } from '@playwright/test'

import { AppShell } from '../pages/AppShell'
import { AdminApi } from './adminApi'
import { signInAs } from './session'

interface Fixtures {
  // A page with a fresh session of the seeded administrator; navigate it to the page under test.
  adminPage: AppShell
  // The admin API, for arranging the test's own data and checking effects the panel does not show.
  api: AdminApi
}

export const test = base.extend<Fixtures>({
  adminPage: async ({ page }, use) => {
    await signInAs(page)
    await use(new AppShell(page))
  },
  api: async ({ request }, use) => {
    await use(await AdminApi.signIn(request))
  },
})

export { expect } from '@playwright/test'
