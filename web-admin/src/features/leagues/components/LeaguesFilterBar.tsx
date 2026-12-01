// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useTranslation } from 'react-i18next'
import { Box, Button, Checkbox, FormControlLabel, MenuItem, Paper, Switch, TextField, Typography } from '@mui/material'
import SearchIcon from '@mui/icons-material/Search'

import { type ExternalProviderInfoResponse } from '@/features/providers/api/generated/models'
import { ProviderFilterSelect } from '@/features/providers/components/ProviderFilterSelect'
import { SearchField } from '@/shared/components/SearchField'
import { MAX_FILTER_TEXT_LENGTH } from '@/shared/model/filterSearch'
import { type LookupOption } from '@/shared/model/lookup'

import { type LeaguesFilters } from '../model/leaguesSearch'

const selectSx = { minWidth: 150 } as const

// Values of the monitored select; the empty value means "all".
type MonitoredValue = '' | 'yes' | 'no'

const toMonitoredValue = (monitored: boolean | undefined): MonitoredValue =>
  monitored === undefined ? '' : monitored ? 'yes' : 'no'

const fromMonitoredValue = (value: MonitoredValue): boolean | undefined => (value === '' ? undefined : value === 'yes')

interface LeaguesFilterBarProps {
  filters: LeaguesFilters
  hasActiveFilters: boolean
  sports: LookupOption[]
  providers: ExternalProviderInfoResponse[]
  onChange: (patch: Partial<LeaguesFilters>) => void
  onClear: () => void
}

export const LeaguesFilterBar = ({
  filters,
  hasActiveFilters,
  sports,
  providers,
  onChange,
  onClear,
}: LeaguesFilterBarProps) => {
  const { t } = useTranslation()
  // The selected sport is shown once its option is loaded – a select must not get a value it has no option for.
  const sportValue = sports.some((sport) => sport.id === filters.sportId) ? filters.sportId : ''

  return (
    <Paper
      variant="outlined"
      component="section"
      aria-label={t('leagues.filters.label')}
      sx={{ p: 2, mb: 2, borderRadius: 2, display: 'flex', gap: 1.5, alignItems: 'center', flexWrap: 'wrap' }}
    >
      <SearchField
        label={t('leagues.filters.search')}
        value={filters.search}
        onChange={(search) => onChange({ search })}
        maxLength={MAX_FILTER_TEXT_LENGTH}
        startIcon={<SearchIcon fontSize="small" sx={{ color: 'text.disabled' }} />}
        minWidth={240}
      />

      <TextField
        select
        size="small"
        label={t('leagues.filters.sport')}
        value={sportValue}
        onChange={(event) => onChange({ sportId: event.target.value || undefined })}
        sx={selectSx}
      >
        <MenuItem value="">{t('leagues.filters.all')}</MenuItem>
        {sports.map((sport) => (
          <MenuItem key={sport.id} value={sport.id}>
            {sport.name}
          </MenuItem>
        ))}
      </TextField>

      <TextField
        select
        size="small"
        label={t('leagues.filters.monitored')}
        value={toMonitoredValue(filters.monitored)}
        onChange={(event) => onChange({ monitored: fromMonitoredValue(event.target.value as MonitoredValue) })}
        sx={selectSx}
      >
        <MenuItem value="">{t('leagues.filters.all')}</MenuItem>
        <MenuItem value="yes">{t('common.yes')}</MenuItem>
        <MenuItem value="no">{t('common.no')}</MenuItem>
      </TextField>

      <ProviderFilterSelect
        label={t('leagues.filters.provider')}
        value={filters.provider}
        providers={providers}
        onChange={(provider) => onChange({ provider })}
      />

      <FormControlLabel
        control={
          <Checkbox
            size="small"
            checked={filters.manual ?? false}
            onChange={(_, checked) => onChange({ manual: checked || undefined })}
          />
        }
        label={<Typography variant="body2">{t('leagues.filters.manual')}</Typography>}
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
        label={<Typography variant="body2">{t('leagues.filters.showDeleted')}</Typography>}
      />
      {hasActiveFilters && (
        <Button size="small" color="inherit" onClick={onClear}>
          {t('leagues.filters.clear')}
        </Button>
      )}
    </Paper>
  )
}
