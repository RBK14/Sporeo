import { z } from 'zod'

// Mirrors the API validation (FieldLengths.SeasonName).
export const SEASON_NAME_MAX_LENGTH = 100

// Messages are keys of leagues.seasons.form.errors.
export type SeasonFormErrorKey = 'nameRequired' | 'nameTooLong'

const formError = (key: SeasonFormErrorKey) => ({ message: key })

export const seasonFormSchema = z.object({
  name: z.string().trim().min(1, formError('nameRequired')).max(SEASON_NAME_MAX_LENGTH, formError('nameTooLong')),
})

export type SeasonFormValues = z.infer<typeof seasonFormSchema>
