// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useTranslation } from 'react-i18next'
import { Box, Button, FormControlLabel, Paper, Switch, Typography } from '@mui/material'
import SearchIcon from '@mui/icons-material/Search'

import { type ExternalProviderInfoResponse } from '@/features/providers/api/generated/models'
import { ProviderFilterSelect } from '@/features/providers/components/ProviderFilterSelect'
import { SearchField } from '@/shared/components/SearchField'
import { MAX_FILTER_TEXT_LENGTH } from '@/shared/model/filterSearch'

import { type SportsFilters } from '../model/sportsSearch'

interface SportsFilterBarProps {
  filters: SportsFilters
  hasActiveFilters: boolean
  providers: ExternalProviderInfoResponse[]
  onChange: (patch: Partial<SportsFilters>) => void
  onClear: () => void
}

export const SportsFilterBar = ({ filters, hasActiveFilters, providers, onChange, onClear }: SportsFilterBarProps) => {
  const { t } = useTranslation()

  return (
    <Paper
      variant="outlined"
      component="section"
      aria-label={t('sports.filters.label')}
      sx={{ p: 2, mb: 2, borderRadius: 2, display: 'flex', gap: 1.5, alignItems: 'center', flexWrap: 'wrap' }}
    >
      <SearchField
        label={t('sports.filters.search')}
        value={filters.search}
        onChange={(search) => onChange({ search })}
        maxLength={MAX_FILTER_TEXT_LENGTH}
        startIcon={<SearchIcon fontSize="small" sx={{ color: 'text.disabled' }} />}
        minWidth={240}
      />
      <ProviderFilterSelect
        label={t('sports.filters.provider')}
        value={filters.provider}
        providers={providers}
        onChange={(provider) => onChange({ provider })}
      />

      <Box sx={{ flex: 1 }} />

      <FormControlLabel
        control={
          <Switch
            size="small"
            checked={filters.deleted ?? false}
            onChange={(_, checked) => onChange({ deleted: checked || undefined })}
          />
        }
        label={<Typography variant="body2">{t('sports.filters.showDeleted')}</Typography>}
      />
      {hasActiveFilters && (
        <Button size="small" color="inherit" onClick={onClear}>
          {t('sports.filters.clear')}
        </Button>
      )}
    </Paper>
  )
}
