import { useTranslation } from 'react-i18next'
import {
  Autocomplete,
  Box,
  Button,
  Checkbox,
  FormControlLabel,
  MenuItem,
  Paper,
  Switch,
  TextField,
  Typography,
} from '@mui/material'
import SearchIcon from '@mui/icons-material/Search'

import { SearchField } from '@/shared/components/SearchField'
import { FIXTURE_STATUSES, type FixtureStatus } from '@/shared/model/statuses'

import { type FixturesFilters, MAX_FILTER_TEXT_LENGTH } from '../model/fixturesSearch'
import { type LookupOption, type SeasonOption } from '../model/useFixtureFilterOptions'
import { getVenueOptionLabel, type VenueOption, withSelectedVenue } from '../model/venueOption'

const selectSx = { minWidth: 150 } as const

interface FixturesFilterBarProps {
  filters: FixturesFilters
  totalCount: number | undefined
  hasActiveFilters: boolean
  sports: LookupOption[]
  leagues: LookupOption[]
  seasons: SeasonOption[]
  selectedVenue: VenueOption | null
  // The venue from the URL is being loaded – the filter already applies, only its label is missing.
  isSelectedVenueLoading: boolean
  venueOptions: VenueOption[]
  isVenuesLoading: boolean
  onVenuePickerOpen: () => void
  onVenueInputChange: (text: string) => void
  onChange: (patch: Partial<FixturesFilters>) => void
  onSportChange: (sportId?: string) => void
  onLeagueChange: (leagueId?: string) => void
  onClear: () => void
}

// A select's empty value means "all".
const toFilterValue = (value: string) => value || undefined

export const FixturesFilterBar = ({
  filters,
  totalCount,
  hasActiveFilters,
  sports,
  leagues,
  seasons,
  selectedVenue,
  isSelectedVenueLoading,
  venueOptions,
  isVenuesLoading,
  onVenuePickerOpen,
  onVenueInputChange,
  onChange,
  onSportChange,
  onLeagueChange,
  onClear,
}: FixturesFilterBarProps) => {
  const { t } = useTranslation()

  return (
    <Paper
      variant="outlined"
      component="section"
      aria-label={t('fixtures.filters.label')}
      sx={{ p: 2, mb: 2, borderRadius: 2, display: 'flex', gap: 1.5, alignItems: 'center', flexWrap: 'wrap' }}
    >
      <SearchField
        label={t('fixtures.filters.search')}
        value={filters.search}
        onChange={(search) => onChange({ search })}
        maxLength={MAX_FILTER_TEXT_LENGTH}
        startIcon={<SearchIcon fontSize="small" sx={{ color: 'text.disabled' }} />}
        minWidth={240}
      />

      <TextField
        select
        size="small"
        label={t('fixtures.filters.status')}
        value={filters.statuses ?? []}
        onChange={(event) => {
          // A multiple select reports an array of the chosen values.
          const statuses = event.target.value as unknown as FixtureStatus[]
          onChange({ statuses: statuses.length > 0 ? statuses : undefined })
        }}
        sx={selectSx}
        slotProps={{
          select: {
            multiple: true,
            renderValue: (selected) =>
              (selected as FixtureStatus[]).map((status) => t(`common.fixtureStatus.${status}`)).join(', '),
          },
        }}
      >
        {FIXTURE_STATUSES.map((status) => (
          <MenuItem key={status} value={status}>
            <Checkbox size="small" checked={filters.statuses?.includes(status) ?? false} sx={{ p: 0.5, mr: 1 }} />
            {t(`common.fixtureStatus.${status}`)}
          </MenuItem>
        ))}
      </TextField>

      <TextField
        type="date"
        size="small"
        label={t('fixtures.filters.from')}
        value={filters.from ?? ''}
        onChange={(event) => onChange({ from: toFilterValue(event.target.value) })}
        sx={selectSx}
        slotProps={{ inputLabel: { shrink: true }, htmlInput: { max: filters.to } }}
      />
      <TextField
        type="date"
        size="small"
        label={t('fixtures.filters.to')}
        value={filters.to ?? ''}
        onChange={(event) => onChange({ to: toFilterValue(event.target.value) })}
        sx={selectSx}
        slotProps={{ inputLabel: { shrink: true }, htmlInput: { min: filters.from } }}
      />

      <TextField
        select
        size="small"
        label={t('fixtures.filters.sport')}
        value={filters.sportId ?? ''}
        onChange={(event) => onSportChange(toFilterValue(event.target.value))}
        sx={selectSx}
      >
        <MenuItem value="">{t('fixtures.filters.all')}</MenuItem>
        {sports.map((sport) => (
          <MenuItem key={sport.id} value={sport.id}>
            {sport.name}
          </MenuItem>
        ))}
      </TextField>
      <TextField
        select
        size="small"
        label={t('fixtures.filters.league')}
        value={filters.leagueId ?? ''}
        disabled={!filters.sportId}
        onChange={(event) => onLeagueChange(toFilterValue(event.target.value))}
        sx={selectSx}
      >
        <MenuItem value="">{t('fixtures.filters.all')}</MenuItem>
        {leagues.map((league) => (
          <MenuItem key={league.id} value={league.id}>
            {league.name}
          </MenuItem>
        ))}
      </TextField>
      <TextField
        select
        size="small"
        label={t('fixtures.filters.season')}
        value={filters.seasonId ?? ''}
        disabled={!filters.leagueId}
        onChange={(event) => onChange({ seasonId: toFilterValue(event.target.value) })}
        sx={selectSx}
      >
        <MenuItem value="">{t('fixtures.filters.all')}</MenuItem>
        {seasons.map((season) => (
          <MenuItem key={season.id} value={season.id}>
            {season.isCurrent ? `${season.name} (${t('fixtures.filters.currentSeason')})` : season.name}
          </MenuItem>
        ))}
      </TextField>

      <Autocomplete
        size="small"
        options={withSelectedVenue(venueOptions, selectedVenue)}
        value={selectedVenue}
        loading={isVenuesLoading || isSelectedVenueLoading}
        onOpen={onVenuePickerOpen}
        // The API already filters by the typed text.
        filterOptions={(options) => options}
        getOptionLabel={getVenueOptionLabel}
        isOptionEqualToValue={(option, value) => option.id === value.id}
        onChange={(_, venue) => onChange({ venueId: venue?.id })}
        onInputChange={(_, text, reason) => {
          if (reason === 'input') {
            onVenueInputChange(text)
          }
        }}
        noOptionsText={t('fixtures.filters.noOptions')}
        renderInput={(params) => <TextField {...params} label={t('fixtures.filters.venue')} />}
        sx={{ minWidth: 220 }}
      />

      <SearchField
        label={t('fixtures.filters.provider')}
        value={filters.provider}
        onChange={(provider) => onChange({ provider })}
        maxLength={MAX_FILTER_TEXT_LENGTH}
        minWidth={150}
      />

      <FormControlLabel
        control={
          <Checkbox
            size="small"
            checked={filters.manual ?? false}
            onChange={(_, checked) => onChange({ manual: checked || undefined })}
          />
        }
        label={<Typography variant="body2">{t('fixtures.filters.manualOnly')}</Typography>}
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
        label={<Typography variant="body2">{t('fixtures.filters.showDeleted')}</Typography>}
      />
      {hasActiveFilters && (
        <Button size="small" color="inherit" onClick={onClear}>
          {t('fixtures.filters.clear')}
        </Button>
      )}
      {totalCount !== undefined && (
        <Typography
          variant="caption"
          role="status"
          sx={{ color: 'text.disabled', fontWeight: 'fontWeightBold', whiteSpace: 'nowrap' }}
        >
          {t('fixtures.results', { count: totalCount })}
        </Typography>
      )}
    </Paper>
  )
}
