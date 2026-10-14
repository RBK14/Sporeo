import { useTranslation } from 'react-i18next'
import { Alert, Box, Button, LinearProgress } from '@mui/material'

import { EmptyState } from '@/shared/components/EmptyState'
import { ErrorState } from '@/shared/components/ErrorState'
import { FeedbackSnackbar } from '@/shared/components/FeedbackSnackbar'
import { LoadingState } from '@/shared/components/LoadingState'
import { PaginationBar } from '@/shared/components/PaginationBar'
import { usePageSubtitle } from '@/shared/layout/usePageSubtitle'

import { LeagueDialogs } from '../components/LeagueDialogs'
import { LeaguesFilterBar } from '../components/LeaguesFilterBar'
import { LeaguesTable } from '../components/LeaguesTable'
import { LeaguesToolbar } from '../components/LeaguesToolbar'

import { LEAGUES_PAGE_SIZE_OPTIONS } from '../model/leaguesSearch'
import { useLeaguesViewModel } from '../model/useLeaguesViewModel'

// Below this height the whole page scrolls instead of squeezing the table further.
const PAGE_MIN_HEIGHT = 480

export const LeaguesPage = () => {
  const { t } = useTranslation()
  const vm = useLeaguesViewModel()
  usePageSubtitle(t('leagues.description'))

  const retryButton = (
    <Button color="inherit" size="small" onClick={vm.retry} disabled={vm.isFetching}>
      {t('leagues.retry')}
    </Button>
  )

  return (
    // Fills the main area, so a long table scrolls inside its card under a sticky header while the filters and
    // pagination stay visible.
    <Box sx={{ height: '100%', minHeight: PAGE_MIN_HEIGHT, display: 'flex', flexDirection: 'column' }}>
      <LeaguesFilterBar
        filters={vm.search}
        hasActiveFilters={vm.hasActiveFilters}
        providers={vm.providers}
        sports={vm.sportOptions}
        onChange={vm.changeFilters}
        onClear={vm.clearFilters}
      />
      <LeaguesToolbar totalCount={vm.totalCount} onCreate={vm.dialogs.openCreate} />

      {vm.isLoading && <LoadingState label={t('common.states.loading')} />}

      {vm.isLoadError && (
        <ErrorState
          title={t('common.states.errorTitle')}
          message={t('common.states.errorMessage')}
          action={
            <>
              {vm.search.page > 1 && (
                <Button color="inherit" size="small" onClick={() => vm.changePage(1)}>
                  {t('leagues.firstPage')}
                </Button>
              )}
              {retryButton}
            </>
          }
        />
      )}

      {vm.leagues && !vm.isLoadError && (
        <>
          {vm.isStale && (
            <Alert severity="warning" sx={{ mb: 2, borderRadius: 2 }} action={retryButton}>
              {t('leagues.staleData')}
            </Alert>
          )}

          {/* Always rendered, so showing it during a page change does not shift the table. */}
          <LinearProgress sx={{ mb: 1, borderRadius: 1, visibility: vm.isFetching ? 'visible' : 'hidden' }} />

          {vm.leagues.totalCount === 0 ? (
            <EmptyState message={t('leagues.empty')} />
          ) : (
            <>
              {/* Takes only the height of its rows, shrinking to the space left when they do not fit. */}
              <Box sx={{ flex: '0 1 auto', minHeight: 0, display: 'flex', flexDirection: 'column' }}>
                <LeaguesTable leagues={vm.leagues.leagues} onOpenDialog={vm.dialogs.openDialog} />
              </Box>
              <PaginationBar
                page={vm.search.page}
                pageSize={vm.search.pageSize}
                totalCount={vm.leagues.totalCount}
                onPageChange={vm.changePage}
                pageSizeSelect={{
                  options: LEAGUES_PAGE_SIZE_OPTIONS,
                  label: t('leagues.pagination.leaguesPerPage'),
                  onChange: vm.changePageSize,
                }}
              />
            </>
          )}
        </>
      )}

      <LeagueDialogs dialogs={vm.dialogs} />
      <FeedbackSnackbar feedback={vm.feedback} />
    </Box>
  )
}
