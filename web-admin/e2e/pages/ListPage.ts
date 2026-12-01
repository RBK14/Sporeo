// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type Locator, type Page, expect } from '@playwright/test'

import { message } from './ui'

// A list page of the panel (leagues, fixtures, venues): a search field, a table whose rows link to the details page
// and icon buttons named after the action and the record (e.g. "Delete Arsenal vs Chelsea").
export class ListPage {
  readonly page: Page
  private readonly path: string
  private readonly searchLabel: string

  constructor(page: Page, path: string, searchLabel: string) {
    this.page = page
    this.path = path
    this.searchLabel = searchLabel
  }

  async goto() {
    await this.page.goto(this.path)
    await expect(this.page.getByRole('table')).toBeVisible()
  }

  async search(text: string) {
    await this.page.getByRole('textbox', { name: this.searchLabel }).fill(text)
  }

  // The link to the details page of the record; its row holds the record's other cells and actions.
  link(name: string): Locator {
    return this.page.getByRole('table').getByRole('link', { name, exact: true })
  }

  row(name: string): Locator {
    // `has` is resolved inside each row, so it must not start from the table.
    return this.page.getByRole('table').getByRole('row').filter({ has: this.page.getByRole('link', { name, exact: true }) })
  }

  // `action` is the verb of the accessible name, e.g. "Edit", "Change status of", "Return … to synchronization".
  action(label: string): Locator {
    return this.page.getByRole('button', { name: label, exact: true })
  }

  // The position of the record's row among the rows shown (-1 when not shown).
  async rowIndex(name: string): Promise<number> {
    const texts = await this.page.getByRole('table').getByRole('row').allTextContents()
    return texts.findIndex((text) => text.includes(name))
  }

  notification(text: string): Locator {
    return message(this.page, text)
  }
}

export const leaguesPage = (page: Page) => new ListPage(page, '/leagues', 'Search by name')
export const fixturesPage = (page: Page) => new ListPage(page, '/fixtures', 'Search by name')
export const venuesPage = (page: Page) => new ListPage(page, '/venues', 'Name, street, city…')
