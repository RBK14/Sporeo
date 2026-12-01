// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useTranslation } from 'react-i18next'
import { Autocomplete, TextField } from '@mui/material'

import { getVenueOptionLabel, type VenueOption, withSelectedVenue } from '../model/venueOption'

interface FixtureVenueFieldProps {
  value: VenueOption | null
  options: VenueOption[]
  isLoading: boolean
  helperText?: string
  onChange: (venue: VenueOption | null) => void
  onBlur: () => void
  onOpen: () => void
  onInputChange: (text: string) => void
}

// Venue picker of the fixture forms. The options are searched by the API (useVenueOptions).
export const FixtureVenueField = ({
  value,
  options,
  isLoading,
  helperText,
  onChange,
  onBlur,
  onOpen,
  onInputChange,
}: FixtureVenueFieldProps) => {
  const { t } = useTranslation()

  return (
    <Autocomplete
      size="small"
      options={withSelectedVenue(options, value)}
      value={value}
      loading={isLoading}
      onOpen={onOpen}
      // The API already filters by the typed text.
      filterOptions={(venues) => venues}
      getOptionLabel={getVenueOptionLabel}
      isOptionEqualToValue={(option, selected) => option.id === selected.id}
      onChange={(_, venue) => onChange(venue)}
      onBlur={onBlur}
      onInputChange={(_, text, reason) => {
        if (reason === 'input') {
          onInputChange(text)
        }
      }}
      noOptionsText={t('fixtures.filters.noOptions')}
      renderInput={(params) => <TextField {...params} label={t('fixtures.form.venue')} helperText={helperText} />}
    />
  )
}
