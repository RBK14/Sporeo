import { useTranslation } from 'react-i18next'
import { Alert, Box, Button, LinearProgress, Snackbar } from '@mui/material'
import RefreshIcon from '@mui/icons-material/Refresh'

import { EmptyState } from '@/shared/components/EmptyState'
import { ErrorState } from '@/shared/components/ErrorState'
import { LoadingState } from '@/shared/components/LoadingState'
import { PageHeader } from '@/shared/components/PageHeader'

import { CatalogPagination } from '../components/CatalogPagination'
import { CatalogSportAccordion } from '../components/CatalogSportAccordion'
import { MonitoringChangesBar } from '../components/MonitoringChangesBar'

import { useCatalogViewModel } from '../model/useCatalogViewModel'

export const CatalogPage = () => {
  const { t } = useTranslation()
  const vm = useCatalogViewModel()

  return (
    <Box>
      <PageHeader
        description={t('catalog.description')}
        actions={
          <Button variant="outlined" startIcon={<RefreshIcon />} onClick={vm.refresh} disabled={vm.isFetching}>
            {t('catalog.refresh')}
          </Button>
        }
      />

      <Alert severity="info" sx={{ mb: 2, borderRadius: 2 }}>
        {t('catalog.info')}
      </Alert>

      {vm.isLoading && <LoadingState label={t('common.states.loading')} />}

      {vm.isError && <ErrorState title={t('common.states.errorTitle')} message={t('common.states.errorMessage')} />}

      {vm.catalog && !vm.isError && (
        <>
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
              <CatalogPagination
                page={vm.page}
                pageSize={vm.pageSize}
                totalCount={vm.catalog.totalCount}
                onPageChange={vm.changePage}
                onPageSizeChange={vm.changePageSize}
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
