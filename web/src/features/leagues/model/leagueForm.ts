import { z } from 'zod'

import { type CreateLeagueRequest, type UpdateLeagueMetadataRequest } from '../api/generated/models'

// Mirror the API validation (FieldLengths.LeagueName, FieldLengths.Country).
export const LEAGUE_NAME_MAX_LENGTH = 200
export const LEAGUE_COUNTRY_MAX_LENGTH = 100

// Messages are keys of leagues.form.errors.
export type LeagueFormErrorKey = 'sportRequired' | 'nameRequired' | 'nameTooLong' | 'countryTooLong'

const formError = (key: LeagueFormErrorKey) => ({ message: key })

// Shared by the create and edit forms; the sport is chosen only when creating (the API keeps it on edit).
export const leagueFormSchema = z.object({
  sportId: z.string(),
  name: z.string().trim().min(1, formError('nameRequired')).max(LEAGUE_NAME_MAX_LENGTH, formError('nameTooLong')),
  country: z.string().trim().max(LEAGUE_COUNTRY_MAX_LENGTH, formError('countryTooLong')),
})

export const leagueCreateSchema = leagueFormSchema.extend({
  sportId: z.string().min(1, formError('sportRequired')),
})

export type LeagueFormValues = z.infer<typeof leagueFormSchema>

// A blank country is no country.
const toCountry = (country: string) => country || null

export const toCreateLeagueRequest = (values: LeagueFormValues): CreateLeagueRequest => ({
  sportId: values.sportId,
  name: values.name,
  country: toCountry(values.country),
})

export const toUpdateLeagueMetadataRequest = (values: LeagueFormValues): UpdateLeagueMetadataRequest => ({
  name: values.name,
  country: toCountry(values.country),
})
