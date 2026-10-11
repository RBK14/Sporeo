import { useTranslation } from 'react-i18next'
import { Alert, Box, Button, LinearProgress, Snackbar } from '@mui/material'

import { EmptyState } from '@/shared/components/EmptyState'
import { ErrorState } from '@/shared/components/ErrorState'
import { LoadingState } from '@/shared/components/LoadingState'
import { PaginationBar } from '@/shared/components/PaginationBar'
import { usePageSubtitle } from '@/shared/layout/usePageSubtitle'

import { FixtureConfirmDialog } from '../components/FixtureConfirmDialog'
import { FixtureEditDialog } from '../components/FixtureEditDialog'
import { FixturesFilterBar } from '../components/FixturesFilterBar'
import { FixturesTable } from '../components/FixturesTable'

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
        totalCount={vm.fixtures?.totalCount}
        hasActiveFilters={vm.hasActiveFilters}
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
                <FixturesTable fixtures={vm.fixtures.fixtures} onOpenDialog={vm.openDialog} />
              </Box>
              <PaginationBar
                page={vm.search.page}
                pageSize={vm.search.pageSize}
                pageSizeOptions={FIXTURES_PAGE_SIZE_OPTIONS}
                totalCount={vm.fixtures.totalCount}
                labelRowsPerPage={t('fixtures.pagination.fixturesPerPage')}
                onPageChange={vm.changePage}
                onPageSizeChange={vm.changePageSize}
              />
            </>
          )}
        </>
      )}

      {vm.dialog?.kind === 'edit' && (
        <FixtureEditDialog fixtureId={vm.dialog.fixture.id} onClose={vm.closeDialog} onSaved={vm.completeEdit} />
      )}
      {vm.dialog && vm.dialog.kind !== 'edit' && (
        <FixtureConfirmDialog
          command={vm.dialog.kind}
          fixture={vm.dialog.fixture}
          isPending={vm.isCommandPending}
          error={vm.commandError}
          onClose={vm.closeDialog}
          onConfirm={vm.confirmCommand}
        />
      )}

      <Snackbar
        open={vm.isFeedbackVisible}
        autoHideDuration={4000}
        onClose={vm.dismissFeedback}
        anchorOrigin={{ vertical: 'bottom', horizontal: 'center' }}
      >
        <Alert severity="success" variant="filled" onClose={vm.dismissFeedback}>
          {vm.feedback && t(`fixtures.feedback.${vm.feedback}`)}
        </Alert>
      </Snackbar>
    </Box>
  )
}
