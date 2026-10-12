import { useTranslation } from 'react-i18next'
import { Alert, Box, Button, LinearProgress } from '@mui/material'

import { EmptyState } from '@/shared/components/EmptyState'
import { ErrorState } from '@/shared/components/ErrorState'
import { FeedbackSnackbar } from '@/shared/components/FeedbackSnackbar'
import { LoadingState } from '@/shared/components/LoadingState'
import { PaginationBar } from '@/shared/components/PaginationBar'
import { usePageSubtitle } from '@/shared/layout/usePageSubtitle'

import { VenueDialogs } from '../components/VenueDialogs'
import { VenuesFilterBar } from '../components/VenuesFilterBar'
import { VenuesTable } from '../components/VenuesTable'
import { VenuesToolbar } from '../components/VenuesToolbar'

import { useVenuesViewModel } from '../model/useVenuesViewModel'
import { VENUES_PAGE_SIZE_OPTIONS } from '../model/venuesSearch'

// Below this height the whole page scrolls instead of squeezing the table further.
const PAGE_MIN_HEIGHT = 480

export const VenuesPage = () => {
  const { t } = useTranslation()
  const vm = useVenuesViewModel()
  usePageSubtitle(t('venues.description'))

  const retryButton = (
    <Button color="inherit" size="small" onClick={vm.retry} disabled={vm.isFetching}>
      {t('venues.retry')}
    </Button>
  )

  return (
    // Fills the main area, so a long table scrolls inside its card under a sticky header while the filters and
    // pagination stay visible.
    <Box sx={{ height: '100%', minHeight: PAGE_MIN_HEIGHT, display: 'flex', flexDirection: 'column' }}>
      <VenuesFilterBar
        filters={vm.search}
        hasActiveFilters={vm.hasActiveFilters}
        onChange={vm.changeFilters}
        onClear={vm.clearFilters}
      />
      <VenuesToolbar
        totalCount={vm.venues?.totalCount}
        isNeedsReview={vm.isNeedsReview}
        onToggleNeedsReview={vm.toggleNeedsReview}
        onCreate={vm.dialogs.openCreate}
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
                  {t('venues.firstPage')}
                </Button>
              )}
              {retryButton}
            </>
          }
        />
      )}

      {vm.venues && !vm.isLoadError && (
        <>
          {vm.isStale && (
            <Alert severity="warning" sx={{ mb: 2, borderRadius: 2 }} action={retryButton}>
              {t('venues.staleData')}
            </Alert>
          )}

          {/* Always rendered, so showing it during a page change does not shift the table. */}
          <LinearProgress sx={{ mb: 1, borderRadius: 1, visibility: vm.isFetching ? 'visible' : 'hidden' }} />

          {vm.venues.totalCount === 0 ? (
            <EmptyState message={t('venues.empty')} />
          ) : (
            <>
              {/* Takes only the height of its rows, shrinking to the space left when they do not fit. */}
              <Box sx={{ flex: '0 1 auto', minHeight: 0, display: 'flex', flexDirection: 'column' }}>
                <VenuesTable venues={vm.venues.venues} onOpenDialog={vm.dialogs.openDialog} />
              </Box>
              <PaginationBar
                page={vm.search.page}
                pageSize={vm.search.pageSize}
                totalCount={vm.venues.totalCount}
                onPageChange={vm.changePage}
                pageSizeSelect={{
                  options: VENUES_PAGE_SIZE_OPTIONS,
                  label: t('venues.pagination.venuesPerPage'),
                  onChange: vm.changePageSize,
                }}
              />
            </>
          )}
        </>
      )}

      <VenueDialogs dialogs={vm.dialogs} />
      <FeedbackSnackbar feedback={vm.feedback} />
    </Box>
  )
}
