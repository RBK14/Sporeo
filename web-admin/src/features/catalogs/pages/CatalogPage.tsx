// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useTranslation } from 'react-i18next'
import { Alert, AlertTitle, Box, Button, LinearProgress } from '@mui/material'
import RefreshIcon from '@mui/icons-material/Refresh'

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

  const retryButton = (
    <Button color="inherit" size="small" onClick={vm.retry} disabled={vm.isFetching}>
      {t('catalog.retry')}
    </Button>
  )

  return (
    <Box>
      <Alert severity="info" sx={{ mb: 2, borderRadius: 2 }}>
        {t('catalog.info')}
      </Alert>

      {vm.isLoading && <LoadingState label={t('common.states.loading')} />}

      {!vm.isLoading && (
        <Box sx={{ display: 'flex', justifyContent: 'flex-end', mb: 2 }}>
          <Button
            variant="outlined"
            size="small"
            startIcon={<RefreshIcon />}
            onClick={vm.refreshCatalog}
            disabled={vm.isRefreshing}
          >
            {t('catalog.refresh')}
          </Button>
        </Box>
      )}

      {vm.isCatalogUnavailable && (
        <Alert severity="info" variant="outlined" action={retryButton}>
          <AlertTitle>{t('catalog.unavailableTitle')}</AlertTitle>
          {t('catalog.unavailable')}
        </Alert>
      )}

      {vm.isLoadError && (
        <ErrorState
          title={t('common.states.errorTitle')}
          error={vm.loadError}
          action={
            <>
              {vm.page > 1 && (
                <Button color="inherit" size="small" onClick={() => vm.changePage(1)}>
                  {t('catalog.firstPage')}
                </Button>
              )}
              {retryButton}
            </>
          }
        />
      )}

      {vm.catalog && !vm.isLoadError && !vm.isCatalogUnavailable && (
        <>
          {vm.isStale && (
            <Alert
              severity="warning"
              sx={{ mb: 2, borderRadius: 2 }}
              action={retryButton}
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
                    key={`${sport.providerKey}:${sport.providerId}`}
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
          error={vm.saveError}
          onDiscard={vm.discardChanges}
          onSave={vm.saveChanges}
        />
      )}
    </Box>
  )
}
