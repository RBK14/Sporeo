// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type Page, expect } from '@playwright/test'

// The layout around every page of the panel: the top bar with the account menu and the side navigation.
export class AppShell {
  readonly page: Page

  constructor(page: Page) {
    this.page = page
  }

  get accountMenu() {
    return this.page.getByRole('button', { name: 'Account menu' })
  }

  async expectSignedIn() {
    await expect(this.accountMenu).toBeVisible()
  }

  async signOut() {
    await this.accountMenu.click()
    await this.page.getByRole('menuitem', { name: 'Log out', exact: true }).click()
  }
}
