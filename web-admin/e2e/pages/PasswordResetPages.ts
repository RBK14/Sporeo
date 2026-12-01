// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type Page, expect } from '@playwright/test'

import { type EmailLink } from '../support/mailpit'

export class ForgotPasswordPage {
  readonly page: Page

  constructor(page: Page) {
    this.page = page
  }

  async expectOpen() {
    await expect(this.page.getByRole('heading', { name: 'Reset your password' })).toBeVisible()
  }

  async requestLink(email: string) {
    await this.page.getByRole('textbox', { name: 'E-mail', exact: true }).fill(email)
    await this.page.getByRole('button', { name: 'Send the link' }).click()
    await expect(this.page.getByRole('alert')).toContainText('a link to reset the password is on its way')
  }
}

export class ResetPasswordPage {
  readonly page: Page

  constructor(page: Page) {
    this.page = page
  }

  // Opens the link from the e-mail, as the administrator would.
  async open({ userId, token }: EmailLink) {
    const query = new URLSearchParams({ userId, token })
    await this.page.goto(`/reset-password?${query.toString()}`)
    await expect(this.page.getByRole('heading', { name: 'Set a new password' })).toBeVisible()
  }

  async setPassword(password: string) {
    // By role: the label element also holds the required mark (*), so its text is not the field name.
    await this.page.getByRole('textbox', { name: 'New password', exact: true }).fill(password)
    await this.page.getByRole('textbox', { name: 'Repeat the new password', exact: true }).fill(password)
    await this.page.getByRole('button', { name: 'Set the password' }).click()
    await expect(this.page.getByRole('alert')).toContainText('Your password has been changed')
  }
}
