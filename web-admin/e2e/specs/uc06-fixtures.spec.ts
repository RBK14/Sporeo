// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type Page } from '@playwright/test'

import { fixturesPage } from '../pages/ListPage'
import { chooseOption, dialog, failWith, selectField, textField } from '../pages/ui'
import { daysFromNow } from '../support/adminApi'
import { uniqueName } from '../support/names'
import { expect, test } from '../support/test'

// Provider data (backend/tests/E2E/Stubs): fixtures of the English Premier League, synced when the environment starts.
// The tests only open the dialogs on them; every change is made on the test's own local fixtures.
const LEAGUE = 'English Premier League'
const LATEST_FIXTURE = 'Tottenham Hotspur vs Arsenal' // +6 days
const UPCOMING_FIXTURE = 'Liverpool vs Manchester United' // +3 days, scheduled
const FINISHED_FIXTURE = 'Arsenal vs Liverpool' // -6 days, finished
const DETAILS_FIXTURE = { name: 'Arsenal vs Chelsea', providerId: '2400101' }

// A date for the datetime-local field of the form.
const toLocalInput = (date: Date) => date.toISOString().slice(0, 16)

const filterByLeague = async (page: Page) => {
  await chooseOption(page, page, 'Sport', 'Soccer')
  await chooseOption(page, page, 'League', LEAGUE)
}

// UC-06
// Postcondition: the administrator has found the fixture, and the changes made have been saved.
test.describe('UC-06 Fixtures', () => {
  test('main scenario: fixtures are listed latest first, filtered, and open with their sync and audit data', async ({
    adminPage,
  }) => {
    const { page } = adminPage
    const fixtures = fixturesPage(page)
    await fixtures.goto()

    await filterByLeague(page)

    await expect(fixtures.row(LATEST_FIXTURE)).toBeVisible()
    await expect(fixtures.row(FINISHED_FIXTURE)).toBeVisible()
    expect(await fixtures.rowIndex(LATEST_FIXTURE)).toBeLessThan(await fixtures.rowIndex(FINISHED_FIXTURE))

    await fixtures.link(DETAILS_FIXTURE.name).click()

    await expect(page.getByRole('heading', { name: DETAILS_FIXTURE.name })).toBeVisible()
    await expect(page.getByText('Provider ID')).toBeVisible()
    await expect(page.getByText(DETAILS_FIXTURE.providerId)).toBeVisible()
    await expect(page.getByText('Created', { exact: true })).toBeVisible()
  })

  test('3a: choosing a sport and a league narrows the leagues and seasons offered', async ({ adminPage }) => {
    const { page } = adminPage
    const fixtures = fixturesPage(page)
    await fixtures.goto()
    await expect(selectField(page, 'League')).toBeDisabled()
    await expect(selectField(page, 'Season')).toBeDisabled()

    await filterByLeague(page)

    await selectField(page, 'Season').click()
    await expect(page.getByRole('option', { name: '2026-2027 (Current)' })).toBeVisible()
    await page.keyboard.press('Escape')

    // Back to all sports: the league and season filters are reset and locked again.
    await chooseOption(page, page, 'Sport', 'All')
    await expect(selectField(page, 'League')).toBeDisabled()
  })

  test('4a: no matching fixtures are reported', async ({ adminPage }) => {
    const fixtures = fixturesPage(adminPage.page)
    await fixtures.goto()

    await fixtures.search(uniqueName('nothing'))

    await expect(adminPage.page.getByText('No fixtures match the selected filters.')).toBeVisible()
  })

  test('5a: a local fixture is created as scheduled', async ({ adminPage }) => {
    const { page } = adminPage
    const name = uniqueName('fixture')
    const fixtures = fixturesPage(page)
    await fixtures.goto()

    await page.getByRole('button', { name: 'Add fixture' }).click()
    const form = dialog(page, 'New fixture')
    await chooseOption(page, form, 'Sport', 'Soccer')
    await textField(form, 'Name').fill(name)
    await form.getByLabel(/Start date and time/).fill(toLocalInput(daysFromNow(10)))
    await form.getByRole('button', { name: 'Add' }).click()

    await expect(fixtures.notification('Fixture added.')).toBeVisible()
    await fixtures.search(name)
    await expect(fixtures.row(name)).toContainText('Scheduled')
    await expect(fixtures.row(name)).toContainText('Local only')
  })

  test('6a: editing a provider fixture warns that saving locks it from the sync', async ({ adminPage }) => {
    const { page } = adminPage
    const fixtures = fixturesPage(page)
    await fixtures.goto()
    await fixtures.search(UPCOMING_FIXTURE)

    await fixtures.action(`Edit ${UPCOMING_FIXTURE}`).click()

    const form = dialog(page, 'Edit fixture')
    await expect(form).toContainText('Saving locks the fixture: later data from TheSportsDB will no longer overwrite it.')
    await form.getByRole('button', { name: 'Close' }).click()
  })

  test('6b: only the statuses allowed for the current one are offered', async ({ adminPage, api }) => {
    const { page } = adminPage
    const fixtures = fixturesPage(page)
    await fixtures.goto()
    await fixtures.search(UPCOMING_FIXTURE)

    await fixtures.link(UPCOMING_FIXTURE).click()
    await page.getByRole('button', { name: 'Change status', exact: true }).click()
    let form = dialog(page, 'Change status')
    await expect(form).toContainText('The change locks the fixture')
    await selectField(form, 'Status').click()
    await expect(page.getByRole('option')).toHaveText(['Scheduled', 'Live', 'Postponed', 'Cancelled', 'Finished'])
    await page.keyboard.press('Escape')
    await form.getByRole('button', { name: 'Back' }).click()

    // A cancelled fixture may only be scheduled or postponed again.
    const name = uniqueName('cancelled')
    const fixtureId = await api.createFixture({ sportId: (await api.sport('Soccer')).id, name, startDate: daysFromNow(10) })
    await api.changeFixtureStatus(fixtureId, 'Cancelled')
    await fixtures.goto()
    await fixtures.search(name)
    await fixtures.link(name).click()
    await page.getByRole('button', { name: 'Change status', exact: true }).click()
    form = dialog(page, 'Change status')
    await selectField(form, 'Status').click()
    await expect(page.getByRole('option')).toHaveText(['Cancelled', 'Scheduled', 'Postponed'])
  })

  test('6c: a finished fixture can no longer be edited or change its status', async ({ adminPage }) => {
    const fixtures = fixturesPage(adminPage.page)
    await fixtures.goto()

    await fixtures.search(FINISHED_FIXTURE)

    await expect(fixtures.row(FINISHED_FIXTURE)).toContainText('Finished')
    await expect(fixtures.action(`Edit ${FINISHED_FIXTURE}`)).toHaveCount(0)
    await expect(fixtures.action(`Delete ${FINISHED_FIXTURE}`)).toBeVisible()

    await fixtures.link(FINISHED_FIXTURE).click()
    await expect(adminPage.page.getByRole('heading', { name: FINISHED_FIXTURE })).toBeVisible()
    await expect(adminPage.page.getByRole('button', { name: 'Change status', exact: true })).toHaveCount(0)
    await expect(adminPage.page.getByRole('button', { name: 'Edit', exact: true })).toHaveCount(0)
  })

  test('6d: a deleted fixture disappears from the search of the mobile app', async ({ adminPage, api }) => {
    const { page } = adminPage
    const point = { latitude: 52.4064, longitude: 16.9252 }
    const venueId = await api.createVenue({ name: uniqueName('venue'), country: 'Poland', ...point })
    const name = uniqueName('fixture')
    const fixtureId = await api.createFixture({ sportId: (await api.sport('Soccer')).id, name, startDate: daysFromNow(4), venueId })
    expect(await api.nearbyFixtureIds(point.latitude, point.longitude)).toContain(fixtureId)
    const fixtures = fixturesPage(page)
    await fixtures.goto()
    await fixtures.search(name)

    await fixtures.action(`Delete ${name}`).click()
    const confirm = dialog(page, 'Delete fixture?')
    await expect(confirm).toContainText('will disappear from the mobile app')
    await confirm.getByRole('button', { name: 'Delete' }).click()

    await expect(fixtures.notification('Fixture deleted.')).toBeVisible()
    await expect(fixtures.row(name)).toHaveCount(0)
    await expect.poll(() => api.nearbyFixtureIds(point.latitude, point.longitude)).not.toContain(fixtureId)
  })

  test('6e: a change of a fixture being synchronized is refused [simulated]', async ({ adminPage, api }) => {
    const { page } = adminPage
    const name = uniqueName('fixture')
    const fixtureId = await api.createFixture({ sportId: (await api.sport('Soccer')).id, name, startDate: daysFromNow(10) })
    await page.route(`**/api/v1/admin/fixtures/${fixtureId}/status`, failWith(409, 'Locking.ResourceBusy'))
    const fixtures = fixturesPage(page)
    await fixtures.goto()
    await fixtures.search(name)

    await fixtures.link(name).click()
    await page.getByRole('button', { name: 'Change status', exact: true }).click()
    const form = dialog(page, 'Change status')
    await chooseOption(page, form, 'Status', 'Postponed')
    await form.getByRole('button', { name: 'Change status' }).click()

    await expect(form.getByRole('alert')).toContainText('The record is being updated right now')
    await form.getByRole('button', { name: 'Back' }).click()
    await expect(page.getByRole('main')).toContainText('Scheduled')
  })
})
