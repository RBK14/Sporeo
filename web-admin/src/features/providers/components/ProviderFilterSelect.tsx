// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useTranslation } from 'react-i18next'
import { MenuItem, TextField } from '@mui/material'

import { type ExternalProviderInfoResponse } from '../api/generated/models'

interface ProviderFilterSelectProps {
  label: string
  value: string | undefined
  providers: ExternalProviderInfoResponse[]
  onChange: (provider: string | undefined) => void
}

// Provider filter of the admin lists: offers the supported providers by name and filters by their key.
export const ProviderFilterSelect = ({ label, value, providers, onChange }: ProviderFilterSelectProps) => {
  const { t } = useTranslation()
  // A select must not get a value it has no option for (providers still loading, or an unknown key from the URL).
  const selectedValue = providers.some((provider) => provider.key === value) ? value : ''

  return (
    <TextField
      select
      size="small"
      label={label}
      value={selectedValue}
      onChange={(event) => onChange(event.target.value || undefined)}
      sx={{ minWidth: 150 }}
    >
      <MenuItem value="">{t('common.provider.all')}</MenuItem>
      {providers.map((provider) => (
        <MenuItem key={provider.key} value={provider.key}>
          {provider.displayName}
        </MenuItem>
      ))}
    </TextField>
  )
}
