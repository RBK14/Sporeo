// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type Locator, type Page, expect } from '@playwright/test'

import { type Credentials } from '../support/env'

export class SignInPage {
  readonly email: Locator
  readonly password: Locator
  readonly submit: Locator
  readonly alert: Locator
  readonly forgotPassword: Locator

  readonly page: Page

  constructor(page: Page) {
    this.page = page
    // By role: the label element also holds the required mark (*), so its text is not the field name.
    this.email = page.getByRole('textbox', { name: 'E-mail', exact: true })
    this.password = page.getByRole('textbox', { name: 'Password', exact: true })
    this.submit = page.getByRole('button', { name: 'Sign in' })
    this.alert = page.getByRole('alert')
    this.forgotPassword = page.getByRole('link', { name: 'Forgot your password?' })
  }

  async goto() {
    await this.page.goto('/login')
    await this.expectOpen()
  }

  async expectOpen() {
    await expect(this.page.getByRole('heading', { name: 'Sign in' })).toBeVisible()
  }

  async signIn({ email, password }: Credentials) {
    await this.email.fill(email)
    await this.password.fill(password)
    await this.submit.click()
  }

  // The message of a field, shown as its helper text.
  fieldError(text: string) {
    return this.page.getByText(text, { exact: true })
  }
}
