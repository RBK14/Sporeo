// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { z } from 'zod'

import { type CreateFixtureRequest } from '../api/generated/models'
import { fixtureFieldsSchema, formError } from './fixtureEditForm'

// A select's empty value means "none".
export const fixtureCreateSchema = fixtureFieldsSchema.extend({
  sportId: z.string().min(1, formError('sportRequired')),
  leagueId: z.string(),
  seasonId: z.string(),
})

export type FixtureCreateValues = z.infer<typeof fixtureCreateSchema>

export const emptyFixtureCreateValues: FixtureCreateValues = {
  sportId: '',
  leagueId: '',
  seasonId: '',
  name: '',
  startDate: '',
  venue: null,
}

export const toCreateFixtureRequest = (values: FixtureCreateValues): CreateFixtureRequest => ({
  sportId: values.sportId,
  leagueId: values.leagueId || null,
  // A season belongs to its league, so it is never sent without one.
  seasonId: (values.leagueId && values.seasonId) || null,
  name: values.name,
  startDate: new Date(values.startDate).toISOString(),
  venueId: values.venue?.id ?? null,
})
