// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useTranslation } from 'react-i18next'
import { createLink } from '@tanstack/react-router'
import { Box, Link, Typography } from '@mui/material'

import { DataTable, type DataTableColumn } from '@/shared/components/DataTable'
import { DeletedChip } from '@/shared/components/DeletedChip'
import { ProviderChip } from '@/shared/components/ProviderChip'
import { RowActions } from '@/shared/components/RowActions'
import { SyncStateChip } from '@/shared/components/SyncStateChip'
import { truncateSx } from '@/shared/styles/truncate'

import { canRunLeagueAction } from '../model/leagueActions'
import { type League, type LeagueDialog, type LeagueDialogKind } from '../model/leagues.types'
import { fromLeagueListItem } from '../model/mapLeagues'
import { leagueActionAppearance } from './leagueActionIcons'

// Below this width the table scrolls inside its card instead of squeezing the columns.
const TABLE_MIN_WIDTH = 1040

const RouterLink = createLink(Link)

interface LeaguesTableProps {
  leagues: League[]
  onOpenDialog: (dialog: LeagueDialog) => void
}

export const LeaguesTable = ({ leagues, onOpenDialog }: LeaguesTableProps) => {
  const { t } = useTranslation()

  // The league column takes the remaining width.
  const columns: DataTableColumn<League>[] = [
    {
      key: 'league',
      label: t('leagues.columns.league'),
      render: (league) => (
        <>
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
            {league.audit.isDeleted && <DeletedChip label={t('leagues.deleted')} deletedOn={league.audit.deletedOn} />}
          </Box>
          {/* The country is optional – a league without one shows only its name. */}
          {league.country && (
            <Typography
              variant="caption"
              component="p"
              title={league.country}
              sx={{ ...truncateSx, color: 'text.disabled' }}
            >
              {league.country}
            </Typography>
          )}
        </>
      ),
    },
    {
      key: 'sport',
      label: t('leagues.columns.sport'),
      width: 150,
      cellSx: truncateSx,
      render: (league) => (
        <RouterLink
          to="/sports/$sportId"
          params={{ sportId: league.sportId }}
          variant="body2"
          color="textSecondary"
          underline="hover"
          title={league.sportName}
        >
          {league.sportName}
        </RouterLink>
      ),
    },
    {
      key: 'currentSeason',
      label: t('leagues.columns.currentSeason'),
      width: 140,
      render: (league) => (
        <Box
          component="span"
          title={league.currentSeasonName ?? undefined}
          sx={{ ...truncateSx, display: 'block', color: league.currentSeasonName ? 'text.primary' : 'text.disabled' }}
        >
          {league.currentSeasonName ?? t('leagues.noSeason')}
        </Box>
      ),
    },
    {
      key: 'seasons',
      label: t('leagues.columns.seasons'),
      width: 90,
      render: (league) => league.seasonsCount,
    },
    {
      key: 'monitored',
      label: t('leagues.columns.monitored'),
      width: 110,
      render: (league) => (
        <Typography
          variant="body2"
          component="span"
          sx={{ fontWeight: 'fontWeightBold', color: league.isMonitored ? 'success.dark' : 'text.disabled' }}
        >
          {league.isMonitored ? t('common.yes') : t('common.no')}
        </Typography>
      ),
    },
    {
      key: 'sync',
      label: t('leagues.columns.sync'),
      width: 170,
      render: (league) => <SyncStateChip syncState={league.syncState} />,
    },
    {
      key: 'provider',
      label: t('leagues.columns.provider'),
      width: 130,
      render: (league) => <ProviderChip provider={league.externalProvider} />,
    },
    {
      key: 'actions',
      label: t('leagues.columns.actions'),
      hideLabel: true,
      width: 168,
      cellSx: { whiteSpace: 'nowrap' },
      render: (league) => {
        const target = fromLeagueListItem(league)
        // Turning monitoring on and off share one slot, so the icons line up across rows.
        const kinds: readonly LeagueDialogKind[] = [
          'edit',
          target.isMonitored ? 'unmonitor' : 'monitor',
          'unlock',
          'delete',
        ]

        return (
          <RowActions
            actions={kinds.map((kind, index) => ({
              key: index === 1 ? 'monitoring' : kind,
              ...leagueActionAppearance[kind],
              label: t(`leagues.actions.${kind}`, { name: league.name }),
              hint: t(`leagues.actions.${kind}Hint`),
              isAvailable: canRunLeagueAction(kind, target),
              onClick: () => onOpenDialog({ kind, league: target }),
            }))}
          />
        )
      },
    },
  ]

  return (
    <DataTable
      rows={leagues}
      columns={columns}
      getRowKey={(league) => league.id}
      isRowMuted={(league) => league.audit.isDeleted}
      minWidth={TABLE_MIN_WIDTH}
    />
  )
}
