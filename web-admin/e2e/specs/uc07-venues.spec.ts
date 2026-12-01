// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type Page } from '@playwright/test'

import { venuesPage } from '../pages/ListPage'
import { dialog, failWith, textField } from '../pages/ui'
import { type AdminApi, daysFromNow } from '../support/adminApi'
import { uniqueName } from '../support/names'
import { expect, test } from '../support/test'

// Provider data (backend/tests/E2E/Stubs): Nominatim and Google find nothing for an address without its own stub,
// so a venue named like that ends up "not found". A name starting with "Tauron Arena" in Kraków is found.
const PROVIDER_NOT_FOUND_VENUE = 'E2E Unmapped Stadium'
const PROVIDER_VENUE = 'Old Trafford'
const TAURON_ARENA = { latitude: '50.0677', longitude: '19.9915' }

// A venue of the test's own that geocoding could not locate.
const createNotFoundVenue = async (api: AdminApi): Promise<string> => {
  const name = uniqueName('unmapped venue')
  await api.createVenue({ name, country: 'Poland' })
  await expect.poll(async () => (await api.venue(name)).geocodingStatus, { timeout: 30_000 }).toBe('NotFound')
  return name
}

const openNeedsReview = async (page: Page) => {
  const venues = venuesPage(page)
  await venues.goto()
  const needsReview = page.getByRole('button', { name: 'Needs review' })
  await needsReview.click()
  await expect(needsReview).toHaveAttribute('aria-pressed', 'true')
  return venues
}

// UC-07
// Postcondition: the venues needing review have a correct location, were sent to geocoding again or were deleted.
test.describe('UC-07 Venues and geolocation', () => {
  test('main scenario: a venue needing review gets its location set by the administrator', async ({ adminPage, api }) => {
    const { page } = adminPage
    const name = await createNotFoundVenue(api)
    const venues = await openNeedsReview(page)

    // The provider venue the geocoding stubs do not know is listed for review as well.
    await venues.search(PROVIDER_NOT_FOUND_VENUE)
    await expect(venues.row(PROVIDER_NOT_FOUND_VENUE)).toContainText('Not found')
    await venues.search(name)
    await expect(venues.row(name)).toContainText('Not found')

    await venues.action(`Set the location of ${name}`).click()
    const form = dialog(page, 'Set location')
    await textField(form, 'City').fill('Kraków')
    await textField(form, 'Country').fill('Poland')
    await textField(form, 'Latitude').fill(TAURON_ARENA.latitude)
    await textField(form, 'Longitude').fill(TAURON_ARENA.longitude)
    await form.getByRole('button', { name: 'Save location' }).click()

    await expect(venues.notification('Location saved.')).toBeVisible()
    await expect(venues.row(name)).toHaveCount(0)
    const venue = await api.venue(name)
    expect(Number(venue.latitude)).toBeCloseTo(Number(TAURON_ARENA.latitude), 4)
    expect(Number(venue.longitude)).toBeCloseTo(Number(TAURON_ARENA.longitude), 4)
  })

  test('1a: a venue added without coordinates is geocoded in the background', async ({ adminPage }) => {
    const { page } = adminPage
    const name = uniqueName('Tauron Arena').replace(/^e2e /, '')
    const venues = venuesPage(page)
    await venues.goto()

    await page.getByRole('button', { name: 'Add venue' }).click()
    const form = dialog(page, 'New venue')
    await textField(form, 'Name').fill(name)
    await textField(form, 'City').fill('Kraków')
    await textField(form, 'Country').fill('Poland')
    await form.getByRole('button', { name: 'Add' }).click()

    await expect(venues.notification('Venue added.')).toBeVisible()
    await venues.search(name)
    await expect(async () => {
      await page.reload()
      await expect(venues.row(name)).toContainText('Located', { timeout: 2_000 })
    }).toPass({ timeout: 30_000 })
  })

  test('6a: a venue without coordinates is sent to geocoding again', async ({ adminPage, api }) => {
    const { page } = adminPage
    const name = await createNotFoundVenue(api)
    const firstAttempt = (await api.venue(name)).lastGeocodingAttemptOn
    const venues = await openNeedsReview(page)
    await venues.search(name)

    await venues.action(`Geocode ${name} again`).click()
    const confirm = dialog(page, 'Geocode again?')
    await expect(confirm).toContainText('runs in the background')
    await confirm.getByRole('button', { name: 'Geocode again' }).click()

    await expect(venues.notification('Geocoding queued.')).toBeVisible()
    // The stubs still find nothing: a new attempt is recorded and the venue stays for review.
    await expect.poll(async () => (await api.venue(name)).lastGeocodingAttemptOn, { timeout: 30_000 }).not.toBe(firstAttempt)
    expect((await api.venue(name)).geocodingStatus).toBe('NotFound')
  })

  test('6b: returning an edited provider venue to the sync warns about overwriting the changes', async ({ adminPage }) => {
    const { page } = adminPage
    const venues = venuesPage(page)
    await venues.goto()
    await venues.search(PROVIDER_VENUE)
    await venues.action(`Rename ${PROVIDER_VENUE}`).click()
    const form = dialog(page, 'Rename venue')
    await expect(form).toContainText('Saving locks the venue from synchronization with TheSportsDB')
    await form.getByRole('button', { name: 'Save' }).click()
    await expect(venues.notification('Venue renamed.')).toBeVisible()

    await venues.action(`Return ${PROVIDER_VENUE} to synchronization`).click()

    const confirm = dialog(page, 'Return to synchronization?')
    await expect(confirm).toContainText('may overwrite the manual changes')
    await confirm.getByRole('button', { name: 'Return to synchronization' }).click()
    await expect(venues.notification('Venue returned to synchronization.')).toBeVisible()
    await expect(venues.action(`Return ${PROVIDER_VENUE} to synchronization`)).toHaveCount(0)
  })

  test('6c: deleting a venue detaches its upcoming fixtures, past ones keep it', async ({ adminPage, api }) => {
    const { page } = adminPage
    const name = uniqueName('venue')
    const venueId = await api.createVenue({ name, country: 'Poland', latitude: 52.2297, longitude: 21.0122 })
    const sportId = (await api.sport('Soccer')).id
    const upcomingId = await api.createFixture({ sportId, name: uniqueName('upcoming'), startDate: daysFromNow(5), venueId })
    const pastId = await api.createFixture({ sportId, name: uniqueName('past'), startDate: daysFromNow(-5), venueId })
    const venues = venuesPage(page)
    await venues.goto()
    await venues.search(name)

    await venues.action(`Delete ${name}`).click()
    const confirm = dialog(page, 'Delete venue?')
    await expect(confirm).toContainText('2 fixtures are assigned in total – upcoming ones lose the venue, past ones keep it.')
    await confirm.getByRole('button', { name: 'Delete' }).click()

    await expect(venues.notification('Venue deleted.')).toBeVisible()
    await expect(venues.row(name)).toHaveCount(0)
    await expect.poll(async () => (await api.fixtureDetails(upcomingId)).venue).toBeNull()
    expect((await api.fixtureDetails(pastId)).venue?.name).toBe(name)
  })

  test('6d: invalid coordinates and an address without a country are marked at the field', async ({ adminPage, api }) => {
    const { page } = adminPage
    const name = uniqueName('venue')
    await api.createVenue({ name, country: 'Poland', latitude: 52.2297, longitude: 21.0122 })
    const venues = venuesPage(page)
    await venues.goto()
    await venues.search(name)
    await venues.action(`Set the location of ${name}`).click()
    const form = dialog(page, 'Set location')

    await textField(form, 'Latitude').fill('95')
    await textField(form, 'Street').fill('Marszałkowska 1')
    await textField(form, 'Country').fill('')
    await form.getByRole('button', { name: 'Save location' }).click()

    await expect(form).toContainText('Enter a number between -90 and 90.')
    await expect(form).toContainText('Enter the country of the address.')
    await form.getByRole('button', { name: 'Close' }).click()
  })

  test('7a: a change of a venue being synchronized is refused [simulated]', async ({ adminPage, api }) => {
    const { page } = adminPage
    const name = uniqueName('venue')
    const venueId = await api.createVenue({ name, country: 'Poland', latitude: 52.2297, longitude: 21.0122 })
    await page.route(`**/api/v1/admin/venues/${venueId}/location`, failWith(409, 'Locking.ResourceBusy'))
    const venues = venuesPage(page)
    await venues.goto()
    await venues.search(name)

    await venues.action(`Set the location of ${name}`).click()
    const form = dialog(page, 'Set location')
    await textField(form, 'Latitude').fill('52.23')
    await form.getByRole('button', { name: 'Save location' }).click()

    await expect(form.getByRole('alert')).toContainText('The record is being updated right now')
  })
})
