// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type APIRequestContext, expect } from '@playwright/test'

import { type Credentials, e2eEnv } from './env'
import { waitForEmailLink } from './mailpit'
import { uniqueEmail } from './names'

// Meets the Identity password rules: 8+ characters with a digit, a lowercase and an uppercase letter.
export const TEST_USER_PASSWORD = 'e2e-User-P@ssw0rd'

const post = async (request: APIRequestContext, path: string, data: unknown) => {
  const response = await request.post(`${e2eEnv.apiUrl}${path}`, { data })
  expect(response.ok(), `POST ${path} answered ${response.status()}: ${await response.text()}`).toBeTruthy()
  return response
}

// A new account with a confirmed e-mail and no Admin role, as the mobile app registers it: the address is confirmed
// with the link from the e-mail MailPit caught.
export const registerConfirmedUser = async (request: APIRequestContext, prefix = 'user'): Promise<Credentials> => {
  const credentials = { email: uniqueEmail(prefix), password: TEST_USER_PASSWORD }

  await post(request, '/api/v1/auth/register', { ...credentials, displayName: `E2E ${prefix}` })
  const link = await waitForEmailLink(request, credentials.email, '/confirm-email')
  await post(request, '/api/v1/auth/confirm-email', link)

  return credentials
}
