// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type Locator, type Page, type Route } from '@playwright/test'

// Building blocks shared by the pages of the panel (MUI): dialogs, form fields, selects and the snackbar.

// A dialog is named by its title (aria-labelledby).
export const dialog = (page: Page, title: string): Locator => page.getByRole('dialog', { name: title })

// By role: the label element also holds the required mark (*), so its text is not the field name.
export const textField = (scope: Page | Locator, label: string): Locator =>
  scope.getByRole('textbox', { name: label, exact: true })

// A select is a combobox named by its label followed by the chosen value.
export const selectField = (scope: Page | Locator, label: string): Locator =>
  scope.getByRole('combobox', { name: new RegExp(`^${label}\\b`) })

export const chooseOption = async (page: Page, scope: Page | Locator, label: string, option: string) => {
  await selectField(scope, label).click()
  await page.getByRole('option', { name: option, exact: true }).click()
}

// The confirmation of a change in the snackbar of the panel, or an error shown in a dialog or a page.
export const message = (page: Page, text: string): Locator => page.getByRole('alert').filter({ hasText: text })

// Answers a request of the panel with an API error, to show how the panel handles a failure that cannot be caused
// on the real system on demand (a provider outage, a concurrent change, a record locked by the sync). What the API
// itself does in these cases is covered by the integration tests of the backend.
export const failWith =
  (status: number, code: string) =>
  (route: Route): Promise<void> =>
    route.fulfill({
      status,
      contentType: 'application/problem+json',
      body: JSON.stringify({ status, title: 'Simulated by the end-to-end test', code }),
    })
