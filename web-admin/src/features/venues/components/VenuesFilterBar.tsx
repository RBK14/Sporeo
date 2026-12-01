// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useTranslation } from 'react-i18next'
import { Box, Button, Checkbox, FormControlLabel, MenuItem, Paper, Switch, TextField, Typography } from '@mui/material'
import SearchIcon from '@mui/icons-material/Search'

import { MultiSelectFilter } from '@/shared/components/MultiSelectFilter'
import { SearchField } from '@/shared/components/SearchField'
import { MAX_FILTER_TEXT_LENGTH } from '@/shared/model/filterSearch'
import { GEOCODING_STATUSES } from '@/shared/model/statuses'

import { type VenuesFilters } from '../model/venuesSearch'

// Values of the coordinates select; the empty value means "all".
type CoordinatesValue = '' | 'with' | 'without'

const toCoordinatesValue = (coordinates: boolean | undefined): CoordinatesValue =>
  coordinates === undefined ? '' : coordinates ? 'with' : 'without'

const fromCoordinatesValue = (value: CoordinatesValue): boolean | undefined =>
  value === '' ? undefined : value === 'with'

interface VenuesFilterBarProps {
  filters: VenuesFilters
  hasActiveFilters: boolean
  onChange: (patch: Partial<VenuesFilters>) => void
  onClear: () => void
}

export const VenuesFilterBar = ({ filters, hasActiveFilters, onChange, onClear }: VenuesFilterBarProps) => {
  const { t } = useTranslation()

  return (
    <Paper
      variant="outlined"
      component="section"
      aria-label={t('venues.filters.label')}
      sx={{ p: 2, mb: 2, borderRadius: 2, display: 'flex', gap: 1.5, alignItems: 'center', flexWrap: 'wrap' }}
    >
      <SearchField
        label={t('venues.filters.search')}
        value={filters.search}
        onChange={(search) => onChange({ search })}
        maxLength={MAX_FILTER_TEXT_LENGTH}
        startIcon={<SearchIcon fontSize="small" sx={{ color: 'text.disabled' }} />}
        minWidth={240}
      />

      <MultiSelectFilter
        label={t('venues.filters.geocoding')}
        options={GEOCODING_STATUSES}
        value={filters.geocoding}
        getOptionLabel={(status) => t(`common.geocodingStatus.${status}`)}
        onChange={(geocoding) => onChange({ geocoding })}
        minWidth={170}
      />

      <TextField
        select
        size="small"
        label={t('venues.filters.coordinates')}
        value={toCoordinatesValue(filters.coordinates)}
        onChange={(event) => onChange({ coordinates: fromCoordinatesValue(event.target.value as CoordinatesValue) })}
        sx={{ minWidth: 150 }}
      >
        <MenuItem value="">{t('venues.filters.all')}</MenuItem>
        <MenuItem value="with">{t('venues.filters.withCoordinates')}</MenuItem>
        <MenuItem value="without">{t('venues.filters.withoutCoordinates')}</MenuItem>
      </TextField>

      <SearchField
        label={t('venues.filters.country')}
        value={filters.country}
        onChange={(country) => onChange({ country })}
        maxLength={MAX_FILTER_TEXT_LENGTH}
        minWidth={140}
      />
      <SearchField
        label={t('venues.filters.city')}
        value={filters.city}
        onChange={(city) => onChange({ city })}
        maxLength={MAX_FILTER_TEXT_LENGTH}
        minWidth={140}
      />

      <FormControlLabel
        control={
          <Checkbox
            size="small"
            checked={filters.manual ?? false}
            onChange={(_, checked) => onChange({ manual: checked || undefined })}
          />
        }
        label={<Typography variant="body2">{t('venues.filters.manual')}</Typography>}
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
        label={<Typography variant="body2">{t('venues.filters.showDeleted')}</Typography>}
      />
      {hasActiveFilters && (
        <Button size="small" color="inherit" onClick={onClear}>
          {t('venues.filters.clear')}
        </Button>
      )}
    </Paper>
  )
}
