// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type ParseKeys } from 'i18next'
import { z } from 'zod'

import { type AdminFixtureDetailsResponse, type UpdateFixtureMetadataRequest } from '../api/generated/models'
import { type VenueOption } from './venueOption'

// Mirrors the API validation (FieldLengths.FixtureName).
export const FIXTURE_NAME_MAX_LENGTH = 200

// Keys of fixtures.form.errors, shared by the edit and create forms; the messages are the full i18n keys (see
// fieldErrorText).
export type FixtureFormErrorKey = 'sportRequired' | 'nameRequired' | 'nameTooLong' | 'startDateRequired'

export const formError = (key: FixtureFormErrorKey) => ({ message: `fixtures.form.errors.${key}` satisfies ParseKeys })

const isValidDateTime = (value: string) => !Number.isNaN(new Date(value).getTime())

// Fields of every fixture form.
export const fixtureFieldsSchema = z.object({
  name: z.string().trim().min(1, formError('nameRequired')).max(FIXTURE_NAME_MAX_LENGTH, formError('nameTooLong')),
  // Value of a datetime-local input (yyyy-mm-ddThh:mm) in the user's time zone.
  startDate: z.string().refine(isValidDateTime, formError('startDateRequired')),
  venue: z.custom<VenueOption>().nullable(),
})

export const fixtureEditSchema = fixtureFieldsSchema

export type FixtureEditValues = z.infer<typeof fixtureEditSchema>

const pad = (value: number) => String(value).padStart(2, '0')

const toDateTimeLocal = (iso: string): string => {
  const date = new Date(iso)

  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}T${pad(date.getHours())}:${pad(date.getMinutes())}`
}

export const toFixtureEditValues = (fixture: AdminFixtureDetailsResponse): FixtureEditValues => ({
  name: fixture.name,
  startDate: toDateTimeLocal(fixture.startDate),
  venue: fixture.venue && { id: fixture.venue.id, name: fixture.venue.name, city: fixture.venue.city },
})

// The input has minute precision – an untouched start date is sent as loaded, so its seconds are not lost.
export const toUpdateFixtureMetadataRequest = (
  values: FixtureEditValues,
  fixture: AdminFixtureDetailsResponse,
): UpdateFixtureMetadataRequest => ({
  name: values.name,
  startDate:
    values.startDate === toDateTimeLocal(fixture.startDate)
      ? fixture.startDate
      : new Date(values.startDate).toISOString(),
  venueId: values.venue?.id ?? null,
})
