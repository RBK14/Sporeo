import { useTranslation } from 'react-i18next'
import { Alert, Box, Button, LinearProgress, Snackbar } from '@mui/material'

import { EmptyState } from '@/shared/components/EmptyState'
import { ErrorState } from '@/shared/components/ErrorState'
import { LoadingState } from '@/shared/components/LoadingState'
import { PaginationBar } from '@/shared/components/PaginationBar'
import { usePageSubtitle } from '@/shared/layout/usePageSubtitle'

import { CatalogSportAccordion } from '../components/CatalogSportAccordion'
import { MonitoringChangesBar } from '../components/MonitoringChangesBar'

import { CATALOG_PAGE_SIZE_OPTIONS } from '../model/catalogSearch'
import { useCatalogViewModel } from '../model/useCatalogViewModel'

export const CatalogPage = () => {
  const { t } = useTranslation()
  const vm = useCatalogViewModel()
  usePageSubtitle(t('catalog.description'))

  return (
    <Box>
      <Alert severity="info" sx={{ mb: 2, borderRadius: 2 }}>
        {t('catalog.info')}
      </Alert>

      {vm.isLoading && <LoadingState label={t('common.states.loading')} />}

      {vm.isLoadError && (
        <ErrorState
          title={t('common.states.errorTitle')}
          message={t('common.states.errorMessage')}
          action={
            <>
              {vm.page > 1 && (
                <Button color="inherit" size="small" onClick={() => vm.changePage(1)}>
                  {t('catalog.firstPage')}
                </Button>
              )}
              <Button color="inherit" size="small" onClick={vm.retry} disabled={vm.isFetching}>
                {t('catalog.retry')}
              </Button>
            </>
          }
        />
      )}

      {vm.catalog && !vm.isLoadError && (
        <>
          {vm.isStale && (
            <Alert
              severity="warning"
              sx={{ mb: 2, borderRadius: 2 }}
              action={
                <Button color="inherit" size="small" onClick={vm.retry} disabled={vm.isFetching}>
                  {t('catalog.retry')}
                </Button>
              }
            >
              {t('catalog.staleData')}
            </Alert>
          )}

          {/* Always rendered, so showing it during a page change does not shift the list. */}
          <LinearProgress sx={{ mb: 1, borderRadius: 1, visibility: vm.isFetching ? 'visible' : 'hidden' }} />

          {vm.catalog.totalCount === 0 ? (
            <EmptyState message={t('catalog.empty')} />
          ) : (
            <>
              <Box sx={{ display: 'flex', flexDirection: 'column', gap: 1.5 }}>
                {vm.catalog.sports.map((sport, index) => (
                  <CatalogSportAccordion
                    key={`${sport.providerName}:${sport.providerId}`}
                    sport={sport}
                    defaultExpanded={index === 0}
                    isDisabled={vm.isSaving}
                    isLeagueMonitored={vm.isLeagueMonitored}
                    isLeagueChanged={vm.isLeagueChanged}
                    onToggleLeague={vm.toggleLeague}
                  />
                ))}
              </Box>
              <PaginationBar
                page={vm.page}
                pageSize={vm.pageSize}
                totalCount={vm.catalog.totalCount}
                onPageChange={vm.changePage}
                pageSizeSelect={{
                  options: CATALOG_PAGE_SIZE_OPTIONS,
                  label: t('catalog.pagination.sportsPerPage'),
                  onChange: vm.changePageSize,
                }}
              />
            </>
          )}
        </>
      )}

      {vm.changesCount > 0 && (
        <MonitoringChangesBar
          count={vm.changesCount}
          isSaving={vm.isSaving}
          errorKind={vm.saveErrorKind}
          onDiscard={vm.discardChanges}
          onSave={vm.saveChanges}
        />
      )}

      <Snackbar
        open={vm.isSaveSuccessVisible}
        autoHideDuration={4000}
        onClose={vm.dismissSaveSuccess}
        anchorOrigin={{ vertical: 'bottom', horizontal: 'center' }}
      >
        <Alert severity="success" variant="filled" onClose={vm.dismissSaveSuccess}>
          {t('catalog.saved')}
        </Alert>
      </Snackbar>
    </Box>
  )
}
