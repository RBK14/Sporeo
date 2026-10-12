import { z } from 'zod'

// Mirrors the API validation (FieldLengths.SportName).
export const SPORT_NAME_MAX_LENGTH = 100

// Messages are keys of sports.form.errors.
export type SportFormErrorKey = 'nameRequired' | 'nameTooLong'

const formError = (key: SportFormErrorKey) => ({ message: key })

// Shared by the create and rename forms – a sport has only its name to edit.
export const sportFormSchema = z.object({
  name: z.string().trim().min(1, formError('nameRequired')).max(SPORT_NAME_MAX_LENGTH, formError('nameTooLong')),
})

export type SportFormValues = z.infer<typeof sportFormSchema>
