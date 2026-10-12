import { useTranslation } from 'react-i18next'
import { createLink } from '@tanstack/react-router'
import { Alert, Box, Button, LinearProgress, Link } from '@mui/material'

import { DataTable, type DataTableColumn } from '@/shared/components/DataTable'
import { DeletedChip } from '@/shared/components/DeletedChip'
import { EmptyState } from '@/shared/components/EmptyState'
import { LoadingState } from '@/shared/components/LoadingState'
import { PaginationBar } from '@/shared/components/PaginationBar'
import { ProviderChip } from '@/shared/components/ProviderChip'
import { SectionCard } from '@/shared/components/SectionCard'
import { StatusChip } from '@/shared/components/StatusChip'
import { truncateSx } from '@/shared/styles/truncate'

import { SPORT_LEAGUES_PAGE_SIZE } from '../../model/sportDetailsSearch'
import { type SportLeague, type SportLeaguesPageData } from '../../model/sports.types'

// Below this width the table scrolls inside its card instead of squeezing the columns.
const TABLE_MIN_WIDTH = 640

const PAGE_SIZE_OPTIONS: readonly number[] = [SPORT_LEAGUES_PAGE_SIZE]

const RouterLink = createLink(Link)

interface SportLeaguesCardProps {
  leagues: SportLeaguesPageData | undefined
  page: number
  isLoading: boolean
  isError: boolean
  isFetching: boolean
  onRetry: () => void
  onPageChange: (page: number) => void
}

// One page of the sport's leagues; each name links to the league details.
export const SportLeaguesCard = ({
  leagues,
  page,
  isLoading,
  isError,
  isFetching,
  onRetry,
  onPageChange,
}: SportLeaguesCardProps) => {
  const { t } = useTranslation()

  // The league column takes the remaining width.
  const columns: DataTableColumn<SportLeague>[] = [
    {
      key: 'league',
      label: t('sports.details.leagues.columns.league'),
      render: (league) => (
        <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, minWidth: 0 }}>
          <RouterLink
            to="/leagues/$leagueId"
            params={{ leagueId: league.id }}
            variant="subtitle2"
            color="textPrimary"
            underline="hover"
            title={league.name}
            sx={{ ...truncateSx, minWidth: 0 }}
          >
            {league.name}
          </RouterLink>
          {league.audit.isDeleted && (
            <DeletedChip label={t('sports.details.leagues.deleted')} deletedOn={league.audit.deletedOn} />
          )}
        </Box>
      ),
    },
    {
      key: 'country',
      label: t('sports.details.leagues.columns.country'),
      width: 130,
      cellSx: { ...truncateSx, color: 'text.secondary' },
      render: (league) => league.country ?? '—',
    },
    {
      key: 'currentSeason',
      label: t('sports.details.leagues.columns.currentSeason'),
      width: 130,
      cellSx: { ...truncateSx, color: 'text.secondary' },
      render: (league) => league.currentSeasonName ?? '—',
    },
    {
      key: 'monitoring',
      label: t('sports.details.leagues.columns.monitoring'),
      width: 150,
      render: (league) =>
        league.isMonitored ? (
          <StatusChip label={t('sports.details.leagues.monitored')} color="success" />
        ) : (
          <StatusChip label={t('sports.details.leagues.notMonitored')} />
        ),
    },
    {
      key: 'provider',
      label: t('sports.details.leagues.columns.provider'),
      width: 130,
      render: (league) => <ProviderChip provider={league.externalProvider} />,
    },
  ]

  const retryButton = (
    <Button color="inherit" size="small" onClick={onRetry} disabled={isFetching}>
      {t('sports.details.leagues.retry')}
    </Button>
  )

  return (
    <SectionCard title={t('sports.details.leagues.title')} subtitle={t('sports.details.leagues.subtitle')}>
      {isLoading && <LoadingState label={t('common.states.loading')} />}

      {isError && (
        <Alert severity="error" variant="outlined" sx={{ borderRadius: 2 }} action={retryButton}>
          {t('sports.details.leagues.error')}
        </Alert>
      )}

      {leagues && !isError && (
        <>
          {/* Always rendered, so showing it during a page change does not shift the table. */}
          <LinearProgress sx={{ mb: 1, borderRadius: 1, visibility: isFetching ? 'visible' : 'hidden' }} />

          {leagues.totalCount === 0 ? (
            <EmptyState message={t('sports.details.leagues.empty')} />
          ) : (
            <>
              <DataTable
                rows={leagues.leagues}
                columns={columns}
                getRowKey={(league) => league.id}
                isRowMuted={(league) => league.audit.isDeleted}
                minWidth={TABLE_MIN_WIDTH}
              />
              {leagues.totalCount > SPORT_LEAGUES_PAGE_SIZE && (
                <PaginationBar
                  page={page}
                  pageSize={SPORT_LEAGUES_PAGE_SIZE}
                  pageSizeOptions={PAGE_SIZE_OPTIONS}
                  totalCount={leagues.totalCount}
                  labelRowsPerPage={t('sports.details.leagues.perPage')}
                  onPageChange={onPageChange}
                  // A single page size is offered, so it never changes.
                  onPageSizeChange={() => undefined}
                />
              )}
            </>
          )}
        </>
      )}
    </SectionCard>
  )
}
