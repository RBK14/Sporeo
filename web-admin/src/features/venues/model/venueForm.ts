// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type ParseKeys } from 'i18next'
import { z } from 'zod'

import {
  type AdminVenueDetailsResponse,
  type CreateVenueRequest,
  type UpdateVenueCoordinatesRequest,
  type UpdateVenueMetadataRequest,
} from '../api/generated/models'

// Mirror the API validation (FieldLengths.VenueName, Street, City, Country).
export const VENUE_NAME_MAX_LENGTH = 200
export const VENUE_STREET_MAX_LENGTH = 200
export const VENUE_CITY_MAX_LENGTH = 100
export const VENUE_COUNTRY_MAX_LENGTH = 100

// Keys of venues.form.errors; the messages are the full i18n keys (see fieldErrorText).
export type VenueFormErrorKey =
  | 'nameRequired'
  | 'nameTooLong'
  | 'streetTooLong'
  | 'cityTooLong'
  | 'countryTooLong'
  | 'countryRequired'
  | 'latitudeRange'
  | 'longitudeRange'
  | 'latitudeRequired'
  | 'longitudeRequired'

const formError = (key: VenueFormErrorKey) => ({ message: `venues.form.errors.${key}` satisfies ParseKeys })

const nameSchema = z
  .string()
  .trim()
  .min(1, formError('nameRequired'))
  .max(VENUE_NAME_MAX_LENGTH, formError('nameTooLong'))

// Coordinates are typed as text, so a value being entered (e.g. "-" or "52,") is kept as it is.
const locationFields = {
  street: z.string().trim().max(VENUE_STREET_MAX_LENGTH, formError('streetTooLong')),
  city: z.string().trim().max(VENUE_CITY_MAX_LENGTH, formError('cityTooLong')),
  country: z.string().trim().max(VENUE_COUNTRY_MAX_LENGTH, formError('countryTooLong')),
  latitude: z.string().trim(),
  longitude: z.string().trim(),
}

interface LocationValues {
  street: string
  city: string
  country: string
  latitude: string
  longitude: string
}

// Decimal notation as in the API pattern (an exponent included, as String() writes tiny numbers) – Number() alone
// would also accept e.g. hexadecimal ("0x10") or binary ("0b11") literals.
const DECIMAL_PATTERN = /^[-+]?\d+(\.\d+)?(e[-+]?\d+)?$/i

// A decimal typed with a dot or a comma; null for an empty or invalid value.
export const parseCoordinate = (value: string): number | null => {
  const decimal = value.trim().replace(',', '.')

  return DECIMAL_PATTERN.test(decimal) ? Number(decimal) : null
}

// The location rules of the API: coordinates in range and given as a pair (required by the location endpoint), and
// a country whenever a street or city is given – an address cannot be stored without one.
const refineLocation =
  ({ requireCoordinates }: { requireCoordinates: boolean }) =>
  (values: LocationValues, context: z.RefinementCtx) => {
    const issue = (path: keyof LocationValues, key: VenueFormErrorKey) =>
      context.addIssue({ code: z.ZodIssueCode.custom, path: [path], ...formError(key) })

    const latitude = parseCoordinate(values.latitude)
    const longitude = parseCoordinate(values.longitude)

    if (values.latitude !== '' && (latitude === null || Math.abs(latitude) > 90)) {
      issue('latitude', 'latitudeRange')
    }
    if (values.longitude !== '' && (longitude === null || Math.abs(longitude) > 180)) {
      issue('longitude', 'longitudeRange')
    }
    if (values.latitude === '' && (requireCoordinates || values.longitude !== '')) {
      issue('latitude', 'latitudeRequired')
    }
    if (values.longitude === '' && (requireCoordinates || values.latitude !== '')) {
      issue('longitude', 'longitudeRequired')
    }
    if (values.country === '' && (values.street !== '' || values.city !== '')) {
      issue('country', 'countryRequired')
    }
  }

export const venueCreateSchema = z
  .object({ name: nameSchema, ...locationFields })
  .superRefine(refineLocation({ requireCoordinates: false }))

export const venueEditSchema = z.object({ name: nameSchema })

export const venueLocationSchema = z.object(locationFields).superRefine(refineLocation({ requireCoordinates: true }))

export type VenueCreateValues = z.infer<typeof venueCreateSchema>
export type VenueEditValues = z.infer<typeof venueEditSchema>
export type VenueLocationValues = z.infer<typeof venueLocationSchema>

export const emptyLocationValues: VenueLocationValues = { street: '', city: '', country: '', latitude: '', longitude: '' }

// Blank text is no value.
const orNull = (value: string) => value || null

export const toCreateVenueRequest = (values: VenueCreateValues): CreateVenueRequest => ({
  name: values.name,
  street: orNull(values.street),
  city: orNull(values.city),
  country: orNull(values.country),
  latitude: parseCoordinate(values.latitude),
  longitude: parseCoordinate(values.longitude),
})

export const toUpdateVenueMetadataRequest = (values: VenueEditValues): UpdateVenueMetadataRequest => ({
  name: values.name,
})

export const toVenueLocationValues = (venue: AdminVenueDetailsResponse): VenueLocationValues => ({
  street: venue.address?.street ?? '',
  city: venue.address?.city ?? '',
  country: venue.address?.country ?? '',
  latitude: venue.coordinates ? String(venue.coordinates.latitude) : '',
  longitude: venue.coordinates ? String(venue.coordinates.longitude) : '',
})

// The schema requires both coordinates, so they are numbers here.
export const toUpdateVenueCoordinatesRequest = (values: VenueLocationValues): UpdateVenueCoordinatesRequest => ({
  latitude: parseCoordinate(values.latitude),
  longitude: parseCoordinate(values.longitude),
  street: orNull(values.street),
  city: orNull(values.city),
  country: orNull(values.country),
})
