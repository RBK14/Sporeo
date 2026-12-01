// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type Locator, type Page, expect } from '@playwright/test'

import { message } from './ui'

// The provider catalog: sports as accordions, each with a table of leagues and a monitoring switch per league.
export class CatalogPage {
  readonly page: Page

  constructor(page: Page) {
    this.page = page
  }

  async goto() {
    await this.page.goto('/catalog')
    await expect(this.page.getByRole('button', { name: 'Refresh catalog' })).toBeVisible()
  }

  async expandSport(name: string) {
    const summary = this.page.getByRole('button', { name: new RegExp(`^${name}\\b`) })
    if ((await summary.getAttribute('aria-expanded')) !== 'true') {
      await summary.click()
    }
  }

  monitorSwitch(league: string): Locator {
    return this.page.getByLabel(`Monitor ${league}`, { exact: true })
  }

  get changesBar(): Locator {
    return this.page.getByRole('region', { name: /unsaved change/ })
  }

  async save() {
    await this.changesBar.getByRole('button', { name: 'Save' }).click()
  }

  // Sets the monitoring of the league and saves it, whatever its state was before.
  async setMonitored(league: string, isMonitored: boolean) {
    const toggle = this.monitorSwitch(league)
    if ((await toggle.isChecked()) === isMonitored) {
      return
    }

    await toggle.setChecked(isMonitored)
    await expect(this.changesBar).toContainText('1 unsaved change')
    await this.save()
    await expect(message(this.page, 'Monitoring changes saved.')).toBeVisible()
    await expect(toggle).toBeChecked({ checked: isMonitored })
  }
}
