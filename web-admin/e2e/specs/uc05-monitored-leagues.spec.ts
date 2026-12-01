// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { CatalogPage } from '../pages/CatalogPage'
import { leaguesPage } from '../pages/ListPage'
import { chooseOption, dialog, failWith, message, textField } from '../pages/ui'
import { uniqueName } from '../support/names'
import { expect, test } from '../support/test'

// Provider data (backend/tests/E2E/Stubs): the Polish Ekstraklasa is not monitored when the environment starts, the
// English Premier League and the German Bundesliga are.
const TOGGLED_LEAGUE = 'Polish Ekstraklasa'
const TOGGLED_LEAGUE_FIXTURE = 'Wieczysta Kraków vs Motor Lublin'
const PROVIDER_LEAGUE = 'English Premier League'
const LOCKABLE_LEAGUE = 'German Bundesliga'

// The catalog is one for the whole system, so its tests run one after another (in this file's order).
test.describe.configure({ mode: 'default' })

// UC-05
// Postcondition: the chosen leagues are monitored, and the initial sync of a newly monitored league has been started.
test.describe('UC-05 Monitored leagues', () => {
  test('main scenario: monitoring a league in the catalog imports it and syncs its fixtures', async ({ adminPage, api }) => {
    const { page } = adminPage
    const catalog = new CatalogPage(page)
    await catalog.goto()
    await catalog.expandSport('Soccer')

    // Rerunnable on one environment: a league left monitored by an earlier run is switched off first.
    await catalog.setMonitored(TOGGLED_LEAGUE, false)
    await catalog.setMonitored(TOGGLED_LEAGUE, true)

    const leagues = leaguesPage(page)
    await leagues.goto()
    await leagues.search(TOGGLED_LEAGUE)
    await expect(leagues.row(TOGGLED_LEAGUE)).toContainText('Yes')

    // The initial sync runs in the background: its fixtures and the current season appear in a while.
    await expect.poll(async () => (await api.fixture(TOGGLED_LEAGUE_FIXTURE)).name, { timeout: 30_000 }).toBe(
      TOGGLED_LEAGUE_FIXTURE,
    )
    await leagues.link(TOGGLED_LEAGUE).click()
    await expect(async () => {
      await page.reload()
      await expect(page.getByText('2026-2027').first()).toBeVisible({ timeout: 2_000 })
    }).toPass({ timeout: 30_000 })
  })

  test('2a: an unavailable catalog can be retried or refreshed [simulated]', async ({ adminPage }) => {
    const { page } = adminPage
    await page.route('**/api/v1/admin/catalogs?*', failWith(503, 'Catalog.Unavailable'))

    await page.goto('/catalog')

    await expect(message(page, 'Catalog unavailable')).toBeVisible()
    await expect(page.getByRole('button', { name: 'Try again' })).toBeVisible()
    await expect(page.getByRole('button', { name: 'Refresh catalog' })).toBeVisible()
  })

  test('2a / UC-11: the administrator requests a refresh of the catalog', async ({ adminPage }) => {
    const catalog = new CatalogPage(adminPage.page)
    await catalog.goto()

    await adminPage.page.getByRole('button', { name: 'Refresh catalog' }).click()

    await expect(message(adminPage.page, 'Refresh requested.')).toBeVisible()
  })

  test('5a: a catalog changed meanwhile rejects the whole save [simulated]', async ({ adminPage }) => {
    const { page } = adminPage
    const catalog = new CatalogPage(page)
    await catalog.goto()
    await catalog.expandSport('Soccer')
    await page.route('**/api/v1/admin/catalogs/monitoring', failWith(409, 'Catalog.IdentityMismatch'))
    const toggle = catalog.monitorSwitch('Scottish Premier League')
    const wasMonitored = await toggle.isChecked()

    await toggle.setChecked(!wasMonitored)
    await catalog.save()

    await expect(catalog.changesBar).toContainText('The catalog has changed meanwhile and has been reloaded.')
    await catalog.changesBar.getByRole('button', { name: 'Discard' }).click()
    await expect(toggle).toBeChecked({ checked: wasMonitored })
  })

  test('6a: a local league is created unmonitored and without a provider', async ({ adminPage }) => {
    const { page } = adminPage
    const name = uniqueName('league')
    const leagues = leaguesPage(page)
    await leagues.goto()

    await page.getByRole('button', { name: 'Add league' }).click()
    const form = dialog(page, 'New league')
    await chooseOption(page, form, 'Sport', 'Soccer')
    await textField(form, 'Name').fill(name)
    await textField(form, 'Country').fill('Poland')
    await form.getByRole('button', { name: 'Add' }).click()

    await expect(leagues.notification('League added.')).toBeVisible()
    await leagues.search(name)
    await expect(leagues.row(name)).toContainText('No')
    await expect(leagues.row(name)).toContainText('Local only')
    // Only a league of a provider can be monitored.
    await expect(leagues.action(`Monitor ${name}`)).toHaveCount(0)
  })

  test('6b: editing a provider league warns that saving locks it from the sync', async ({ adminPage }) => {
    const { page } = adminPage
    const leagues = leaguesPage(page)
    await leagues.goto()
    await leagues.search(PROVIDER_LEAGUE)

    await leagues.action(`Edit ${PROVIDER_LEAGUE}`).click()

    const form = dialog(page, 'Edit league')
    await expect(form).toContainText('Saving locks the league from synchronization with TheSportsDB')
    // Closed without saving: the league stays synchronized.
    await form.getByRole('button', { name: 'Close' }).click()
    await expect(leagues.action(`Return ${PROVIDER_LEAGUE} to synchronization`)).toHaveCount(0)
  })

  test('6c: returning an edited provider league to the sync warns about overwriting the changes', async ({ adminPage }) => {
    const { page } = adminPage
    const leagues = leaguesPage(page)
    await leagues.goto()
    await leagues.search(LOCKABLE_LEAGUE)
    await leagues.action(`Edit ${LOCKABLE_LEAGUE}`).click()
    await dialog(page, 'Edit league').getByRole('button', { name: 'Save' }).click()
    await expect(leagues.notification('League saved.')).toBeVisible()

    await leagues.action(`Return ${LOCKABLE_LEAGUE} to synchronization`).click()

    const confirm = dialog(page, 'Return to synchronization?')
    await expect(confirm).toContainText('may overwrite the manual changes')
    await confirm.getByRole('button', { name: 'Return to synchronization' }).click()
    await expect(leagues.notification('League returned to synchronization.')).toBeVisible()
    await expect(leagues.action(`Return ${LOCKABLE_LEAGUE} to synchronization`)).toHaveCount(0)
  })

  test('6d: a deleted league disappears with its seasons and fixtures', async ({ adminPage, api }) => {
    const { page } = adminPage
    const name = uniqueName('league')
    await api.createLeague((await api.sport('Soccer')).id, name)
    const leagues = leaguesPage(page)
    await leagues.goto()
    await leagues.search(name)

    await leagues.action(`Delete ${name}`).click()

    const confirm = dialog(page, 'Delete league?')
    await expect(confirm).toContainText('will be deleted together with everything assigned to it')
    await confirm.getByRole('button', { name: 'Delete' }).click()
    await expect(leagues.notification('League deleted.')).toBeVisible()
    await expect(leagues.row(name)).toHaveCount(0)
  })

  test('6e: an operation on a league being synchronized is refused [simulated]', async ({ adminPage, api }) => {
    const { page } = adminPage
    const name = uniqueName('league')
    const leagueId = await api.createLeague((await api.sport('Soccer')).id, name)
    await page.route(`**/api/v1/admin/leagues/${leagueId}`, (route) =>
      route.request().method() === 'DELETE' ? failWith(409, 'Locking.ResourceBusy')(route) : route.continue(),
    )
    const leagues = leaguesPage(page)
    await leagues.goto()
    await leagues.search(name)

    await leagues.action(`Delete ${name}`).click()
    const confirm = dialog(page, 'Delete league?')
    await confirm.getByRole('button', { name: 'Delete' }).click()

    // The dialog stays open with the reason, so the administrator can try again; the league is kept.
    await expect(confirm.getByRole('alert')).toContainText('The record is being updated right now')
    await confirm.getByRole('button', { name: 'Back' }).click()
    await expect(leagues.row(name)).toBeVisible()
  })
})
