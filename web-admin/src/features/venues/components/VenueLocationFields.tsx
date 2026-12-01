// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useTranslation } from 'react-i18next'
import { type Control, Controller, type FieldValues, type Path } from 'react-hook-form'
import { Box, TextField } from '@mui/material'

import { fieldErrorText } from '@/shared/utils/fieldErrorText'

import {
  VENUE_CITY_MAX_LENGTH,
  VENUE_COUNTRY_MAX_LENGTH,
  VENUE_STREET_MAX_LENGTH,
  type VenueLocationValues,
} from '../model/venueForm'

interface FieldSpec {
  name: keyof VenueLocationValues
  maxLength?: number
  fullRow?: boolean
  // Coordinates are typed as decimals and explain their range.
  coordinate?: { hint: 'latitudeHint' | 'longitudeHint' }
}

const fields: readonly FieldSpec[] = [
  { name: 'street', maxLength: VENUE_STREET_MAX_LENGTH, fullRow: true },
  { name: 'city', maxLength: VENUE_CITY_MAX_LENGTH },
  { name: 'country', maxLength: VENUE_COUNTRY_MAX_LENGTH },
  { name: 'latitude', coordinate: { hint: 'latitudeHint' } },
  { name: 'longitude', coordinate: { hint: 'longitudeHint' } },
]

interface VenueLocationFieldsProps<T extends FieldValues & VenueLocationValues> {
  control: Control<T>
  // Coordinates are required when setting a location, optional when creating a venue.
  requireCoordinates: boolean
}

// Address and coordinates of a venue, shared by the create and location dialogs (two columns, street and the hint
// on full rows).
export const VenueLocationFields = <T extends FieldValues & VenueLocationValues>({
  control,
  requireCoordinates,
}: VenueLocationFieldsProps<T>) => {
  const { t } = useTranslation()

  return (
    <Box sx={{ display: 'grid', gridTemplateColumns: { xs: '1fr', sm: '1fr 1fr' }, gap: 2 }}>
      {fields.map((spec) => (
        <Controller
          key={spec.name}
          // Every form using these fields has them under the same names (T extends VenueLocationValues).
          name={spec.name as Path<T>}
          control={control}
          render={({ field, fieldState }) => (
            <TextField
              {...field}
              fullWidth
              size="small"
              label={t(`venues.form.${spec.name}`)}
              required={!!spec.coordinate && requireCoordinates}
              error={!!fieldState.error}
              helperText={
                fieldErrorText(t, fieldState.error?.message) ??
                (spec.coordinate && t(`venues.form.${spec.coordinate.hint}`))
              }
              slotProps={{ htmlInput: { maxLength: spec.maxLength, inputMode: spec.coordinate ? 'decimal' : undefined } }}
              sx={spec.fullRow ? { gridColumn: '1 / -1' } : undefined}
            />
          )}
        />
      ))}
    </Box>
  )
}
