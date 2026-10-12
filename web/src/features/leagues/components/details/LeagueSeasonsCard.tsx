import { useTranslation } from 'react-i18next'
import { createLink } from '@tanstack/react-router'
import { Box, Button, IconButton, Tooltip, Typography } from '@mui/material'
import AddIcon from '@mui/icons-material/Add'
import DeleteOutlinedIcon from '@mui/icons-material/DeleteOutlined'
import EventNoteOutlinedIcon from '@mui/icons-material/EventNoteOutlined'
import StarBorderIcon from '@mui/icons-material/StarBorder'
import StarIcon from '@mui/icons-material/Star'

import { DataTable, type DataTableColumn } from '@/shared/components/DataTable'
import { DeletedChip } from '@/shared/components/DeletedChip'
import { EmptyState } from '@/shared/components/EmptyState'
import { ProviderChip } from '@/shared/components/ProviderChip'
import { RowActions } from '@/shared/components/RowActions'
import { SectionCard } from '@/shared/components/SectionCard'
import { truncateSx } from '@/shared/styles/truncate'

import { canDeleteSeason, canSetCurrentSeason } from '../../model/leagueActions'
import { type LeagueDetails, type LeagueSeason, type SeasonDialog } from '../../model/leagues.types'

// Below this width the table scrolls inside its card instead of squeezing the columns.
const TABLE_MIN_WIDTH = 560

const IconButtonLink = createLink(IconButton)

interface LeagueSeasonsCardProps {
  league: LeagueDetails
  // Seasons of a deleted league cannot be changed.
  canManage: boolean
  onAdd: () => void
  onOpenDialog: (dialog: SeasonDialog) => void
}

// All seasons of the league (current first, deleted ones muted) – the only place where seasons are managed.
export const LeagueSeasonsCard = ({ league, canManage, onAdd, onOpenDialog }: LeagueSeasonsCardProps) => {
  const { t } = useTranslation()

  // The season column takes the remaining width.
  const columns: DataTableColumn<LeagueSeason>[] = [
    {
      key: 'current',
      label: t('leagues.seasons.columns.current'),
      hideLabel: true,
      width: 48,
      render: (season) =>
        season.isCurrent && (
          <Tooltip title={t('leagues.seasons.current')}>
            <StarIcon aria-label={t('leagues.seasons.current')} sx={{ fontSize: 18, color: 'warning.main' }} />
          </Tooltip>
        ),
    },
    {
      key: 'season',
      label: t('leagues.seasons.columns.season'),
      render: (season) => (
        <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, minWidth: 0 }}>
          <Typography variant="subtitle2" component="span" title={season.name} sx={{ ...truncateSx, minWidth: 0 }}>
            {season.name}
          </Typography>
          {season.audit.isDeleted && (
            <DeletedChip label={t('leagues.seasons.deleted')} deletedOn={season.audit.deletedOn} />
          )}
        </Box>
      ),
    },
    {
      key: 'fixtures',
      label: t('leagues.seasons.columns.fixtures'),
      width: 100,
      render: (season) => season.fixturesCount,
    },
    {
      key: 'provider',
      label: t('leagues.seasons.columns.provider'),
      width: 130,
      render: (season) => <ProviderChip provider={season.externalProvider} />,
    },
    {
      key: 'actions',
      label: t('leagues.seasons.columns.actions'),
      hideLabel: true,
      width: 120,
      cellSx: { whiteSpace: 'nowrap' },
      render: (season) => {
        const fixturesLabel = t('leagues.seasons.actions.fixtures', { name: season.name })

        return (
          <>
            <Tooltip title={t('leagues.seasons.actions.fixturesHint')}>
              <IconButtonLink
                to="/fixtures"
                // Parents are kept, so the fixtures filter bar can offer the league and the season.
                search={{
                  sportId: league.sport.id,
                  leagueId: league.id,
                  seasonId: season.id,
                  deleted: season.audit.isDeleted || undefined,
                }}
                size="small"
                aria-label={fixturesLabel}
              >
                <EventNoteOutlinedIcon fontSize="small" />
              </IconButtonLink>
            </Tooltip>
            <RowActions
              actions={[
                {
                  key: 'setCurrent',
                  icon: <StarBorderIcon fontSize="small" />,
                  color: 'warning',
                  label: t('leagues.seasons.actions.setCurrent', { name: season.name }),
                  hint: t('leagues.seasons.actions.setCurrentHint'),
                  isAvailable: canManage && canSetCurrentSeason(season),
                  onClick: () => onOpenDialog({ kind: 'setCurrent', season }),
                },
                {
                  key: 'delete',
                  icon: <DeleteOutlinedIcon fontSize="small" />,
                  color: 'error',
                  label: t('leagues.seasons.actions.delete', { name: season.name }),
                  hint: t('leagues.seasons.actions.deleteHint'),
                  isAvailable: canManage && canDeleteSeason(season),
                  onClick: () => onOpenDialog({ kind: 'delete', season }),
                },
              ]}
            />
          </>
        )
      },
    },
  ]

  return (
    <SectionCard
      title={`${t('leagues.seasons.title')} (${league.seasonsCount})`}
      subtitle={t('leagues.seasons.subtitle')}
      action={
        canManage && (
          <Button size="small" startIcon={<AddIcon />} onClick={onAdd}>
            {t('leagues.seasons.add')}
          </Button>
        )
      }
    >
      {league.seasons.length === 0 ? (
        <EmptyState message={t('leagues.seasons.empty')} />
      ) : (
        <DataTable
          rows={league.seasons}
          columns={columns}
          getRowKey={(season) => season.id}
          isRowMuted={(season) => season.audit.isDeleted}
          minWidth={TABLE_MIN_WIDTH}
        />
      )}
    </SectionCard>
  )
}
