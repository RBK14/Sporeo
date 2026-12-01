// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type APIRequestContext, expect } from '@playwright/test'

import { e2eEnv } from './env'

interface MailPitMessageSummary {
  ID: string
}

interface MailPitMessage {
  Subject: string
  Text: string
  HTML: string
}

export interface EmailLink {
  userId: string
  token: string
}

const getJson = async <T>(request: APIRequestContext, path: string): Promise<T> => {
  const response = await request.get(`${e2eEnv.mailPitUrl}${path}`)
  expect(response.ok(), `MailPit ${path} answered ${response.status()}`).toBeTruthy()
  return (await response.json()) as T
}

const findLink = (message: MailPitMessage, pagePath: string): EmailLink | null => {
  // The link may be HTML-escaped (&amp;) in the HTML part; the text part has it as is.
  const body = `${message.Text}\n${message.HTML.replaceAll('&amp;', '&')}`
  const match = new RegExp(`https?://[^\\s"'<>]*${pagePath}\\?[^\\s"'<>]+`).exec(body)
  if (!match) {
    return null
  }

  const url = new URL(match[0])
  const userId = url.searchParams.get('userId')
  const token = url.searchParams.get('token')

  return userId && token ? { userId, token } : null
}

// Waits for the e-mail Identity sends to the address and returns the link it carries to a page of the panel
// (/confirm-email or /reset-password). Each test uses its own address, so the newest message is the right one.
export const waitForEmailLink = async (
  request: APIRequestContext,
  to: string,
  pagePath: '/confirm-email' | '/reset-password',
): Promise<EmailLink> => {
  // Filled inside the poll: a closure assignment would not widen a narrowed `let`.
  const found: { link?: EmailLink } = {}

  await expect
    .poll(
      async () => {
        const query = encodeURIComponent(`to:"${to}"`)
        const { messages } = await getJson<{ messages: MailPitMessageSummary[] }>(request, `/api/v1/search?query=${query}`)

        for (const { ID } of messages) {
          const link = findLink(await getJson<MailPitMessage>(request, `/api/v1/message/${ID}`), pagePath)
          if (link) {
            found.link = link
            return true
          }
        }

        return false
      },
      { message: `an e-mail to ${to} with a ${pagePath} link`, timeout: 30_000 },
    )
    .toBe(true)

  return found.link!
}
