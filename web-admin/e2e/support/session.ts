// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type APIRequestContext, type Page, expect } from '@playwright/test'

import { REFRESH_TOKEN_KEY } from '../../src/features/auth/session/refreshTokenStorage'
import { type Credentials, e2eEnv } from './env'

// The OAuth client of the panel: only its tokens carry the Admin role.
const PANEL_CLIENT_ID = 'sporeo-web'

export interface Tokens {
  accessToken: string
  refreshToken: string
}

// The password grant the sign-in page uses, sent directly to the token endpoint of the gateway.
export const requestTokens = async (request: APIRequestContext, { email, password }: Credentials): Promise<Tokens> => {
  const response = await request.post(`${e2eEnv.apiUrl}/connect/token`, {
    form: {
      grant_type: 'password',
      client_id: PANEL_CLIENT_ID,
      username: email,
      password,
      scope: 'offline_access',
    },
  })
  expect(response.ok(), `sign-in of ${email} answered ${response.status()}: ${await response.text()}`).toBeTruthy()

  const body = (await response.json()) as { access_token: string; refresh_token: string }
  return { accessToken: body.access_token, refreshToken: body.refresh_token }
}

// Opens the panel already signed in, without going through the sign-in page (only UC-04 tests that page).
//
// Every refresh rotates the refresh token, and the token server revokes the whole session when a used one comes back,
// so one stored session cannot be shared by the tests (storageState): each test gets a session of its own. The token
// is put into the storage once per tab (the sessionStorage flag survives reloads), so a reload keeps the rotated token
// and a sign-out made by the test is not undone.
export const signInAs = async (page: Page, credentials: Credentials = e2eEnv.admin): Promise<Tokens> => {
  const tokens = await requestTokens(page.request, credentials)

  await page.addInitScript(
    ({ key, refreshToken }) => {
      const flag = 'sporeo.e2e.sessionInjected'
      if (!window.sessionStorage.getItem(flag)) {
        window.localStorage.setItem(key, refreshToken)
        window.sessionStorage.setItem(flag, 'true')
      }
    },
    { key: REFRESH_TOKEN_KEY, refreshToken: tokens.refreshToken },
  )

  return tokens
}
