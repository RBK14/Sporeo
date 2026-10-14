import { useTranslation } from 'react-i18next'
import { Alert, Box, Button, LinearProgress } from '@mui/material'

import { EmptyState } from '@/shared/components/EmptyState'
import { ErrorState } from '@/shared/components/ErrorState'
import { FeedbackSnackbar } from '@/shared/components/FeedbackSnackbar'
import { LoadingState } from '@/shared/components/LoadingState'
import { PaginationBar } from '@/shared/components/PaginationBar'
import { usePageSubtitle } from '@/shared/layout/usePageSubtitle'

import { FixtureDialogs } from '../components/FixtureDialogs'
import { FixturesFilterBar } from '../components/FixturesFilterBar'
import { FixturesTable } from '../components/FixturesTable'
import { FixturesToolbar } from '../components/FixturesToolbar'

import { FIXTURES_PAGE_SIZE_OPTIONS } from '../model/fixturesSearch'
import { useFixturesViewModel } from '../model/useFixturesViewModel'

// Below this height the whole page scrolls instead of squeezing the table further.
const PAGE_MIN_HEIGHT = 480

export const FixturesPage = () => {
  const { t } = useTranslation()
  const vm = useFixturesViewModel()
  usePageSubtitle(t('fixtures.description'))

  const retryButton = (
    <Button color="inherit" size="small" onClick={vm.retry} disabled={vm.isFetching}>
      {t('fixtures.retry')}
    </Button>
  )

  return (
    // Fills the main area, so a long table scrolls inside its card under a sticky header while the filters and
    // pagination stay visible.
    <Box sx={{ height: '100%', minHeight: PAGE_MIN_HEIGHT, display: 'flex', flexDirection: 'column' }}>
      <FixturesFilterBar
        filters={vm.search}
        hasActiveFilters={vm.hasActiveFilters}
        providers={vm.providers}
        sports={vm.sports}
        leagues={vm.leagues}
        seasons={vm.seasons}
        selectedVenue={vm.selectedVenue}
        isSelectedVenueLoading={vm.isSelectedVenueLoading}
        venueOptions={vm.venueOptions}
        isVenuesLoading={vm.isVenuesLoading}
        onVenuePickerOpen={vm.openVenuePicker}
        onVenueInputChange={vm.changeVenueInput}
        onChange={vm.changeFilters}
        onSportChange={vm.changeSport}
        onLeagueChange={vm.changeLeague}
        onClear={vm.clearFilters}
      />
      <FixturesToolbar totalCount={vm.totalCount} onCreate={vm.dialogs.openCreate} />

      {vm.isLoading && <LoadingState label={t('common.states.loading')} />}

      {vm.isLoadError && (
        <ErrorState
          title={t('common.states.errorTitle')}
          message={t('common.states.errorMessage')}
          action={
            <>
              {vm.search.page > 1 && (
                <Button color="inherit" size="small" onClick={() => vm.changePage(1)}>
                  {t('fixtures.firstPage')}
                </Button>
              )}
              {retryButton}
            </>
          }
        />
      )}

      {vm.fixtures && !vm.isLoadError && (
        <>
          {vm.isStale && (
            <Alert severity="warning" sx={{ mb: 2, borderRadius: 2 }} action={retryButton}>
              {t('fixtures.staleData')}
            </Alert>
          )}

          {/* Always rendered, so showing it during a page change does not shift the table. */}
          <LinearProgress sx={{ mb: 1, borderRadius: 1, visibility: vm.isFetching ? 'visible' : 'hidden' }} />

          {vm.fixtures.totalCount === 0 ? (
            <EmptyState message={t('fixtures.empty')} />
          ) : (
            <>
              {/* Takes only the height of its rows, shrinking to the space left when they do not fit. */}
              <Box sx={{ flex: '0 1 auto', minHeight: 0, display: 'flex', flexDirection: 'column' }}>
                <FixturesTable fixtures={vm.fixtures.fixtures} onOpenDialog={vm.dialogs.openDialog} />
              </Box>
              <PaginationBar
                page={vm.search.page}
                pageSize={vm.search.pageSize}
                totalCount={vm.fixtures.totalCount}
                onPageChange={vm.changePage}
                pageSizeSelect={{
                  options: FIXTURES_PAGE_SIZE_OPTIONS,
                  label: t('fixtures.pagination.fixturesPerPage'),
                  onChange: vm.changePageSize,
                }}
              />
            </>
          )}
        </>
      )}

      <FixtureDialogs dialogs={vm.dialogs} />
      <FeedbackSnackbar feedback={vm.feedback} />
    </Box>
  )
}
