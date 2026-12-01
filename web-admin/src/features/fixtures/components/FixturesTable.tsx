// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type ReactElement } from 'react'
import { useTranslation } from 'react-i18next'
import { createLink } from '@tanstack/react-router'
import { Box, Link, Typography } from '@mui/material'
import DeleteOutlinedIcon from '@mui/icons-material/DeleteOutlined'
import EditIcon from '@mui/icons-material/Edit'
import LockOpenIcon from '@mui/icons-material/LockOpen'

import { DataTable, type DataTableColumn } from '@/shared/components/DataTable'
import { DeletedChip } from '@/shared/components/DeletedChip'
import { FixtureStatusChip } from '@/shared/components/FixtureStatusChip'
import { ProviderChip } from '@/shared/components/ProviderChip'
import { RowActions } from '@/shared/components/RowActions'
import { SyncStateChip } from '@/shared/components/SyncStateChip'
import { truncateSx } from '@/shared/styles/truncate'
import { formatDateTime } from '@/shared/utils/formatters'

import { canRunFixtureAction, fromFixtureListItem } from '../model/fixtureActions'
import { type Fixture, type FixtureDialog, type FixtureDialogKind } from '../model/fixtures.types'

// Below this width the table scrolls inside its card instead of squeezing the columns.
const TABLE_MIN_WIDTH = 1000

const RouterLink = createLink(Link)

interface RowActionConfig {
  kind: FixtureDialogKind
  icon: ReactElement
  color?: 'warning' | 'error'
}

const rowActions: readonly RowActionConfig[] = [
  { kind: 'edit', icon: <EditIcon fontSize="small" /> },
  { kind: 'unlock', icon: <LockOpenIcon fontSize="small" />, color: 'warning' },
  { kind: 'delete', icon: <DeleteOutlinedIcon fontSize="small" />, color: 'error' },
]

interface FixturesTableProps {
  fixtures: Fixture[]
  onOpenDialog: (dialog: FixtureDialog) => void
}

export const FixturesTable = ({ fixtures, onOpenDialog }: FixturesTableProps) => {
  const { t } = useTranslation()

  // The fixture column takes the remaining width.
  const columns: DataTableColumn<Fixture>[] = [
    {
      key: 'fixture',
      label: t('fixtures.columns.fixture'),
      render: (fixture) => {
        const hierarchy = [fixture.sportName, fixture.leagueName, fixture.seasonName].filter(Boolean).join(' · ')

        return (
          <>
            <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, minWidth: 0 }}>
              <RouterLink
                to="/fixtures/$fixtureId"
                params={{ fixtureId: fixture.id }}
                variant="subtitle2"
                color="textPrimary"
                underline="hover"
                title={fixture.name}
                sx={{ ...truncateSx, minWidth: 0 }}
              >
                {fixture.name}
              </RouterLink>
              {fixture.audit.isDeleted && (
                <DeletedChip label={t('fixtures.deleted')} deletedOn={fixture.audit.deletedOn} />
              )}
            </Box>
            <Typography
              variant="caption"
              component="p"
              title={hierarchy}
              sx={{ ...truncateSx, color: 'text.disabled' }}
            >
              {hierarchy || '—'}
            </Typography>
          </>
        )
      },
    },
    {
      key: 'startDate',
      label: t('fixtures.columns.startDate'),
      width: 160,
      cellSx: truncateSx,
      render: (fixture) => formatDateTime(fixture.startDate),
    },
    {
      key: 'venue',
      label: t('fixtures.columns.venue'),
      width: 180,
      render: (fixture) => (
        <Box
          component="span"
          title={fixture.venueName ?? undefined}
          sx={{ ...truncateSx, display: 'block', color: fixture.venueName ? 'text.primary' : 'text.disabled' }}
        >
          {fixture.venueName ?? t('fixtures.noVenue')}
        </Box>
      ),
    },
    {
      key: 'status',
      label: t('fixtures.columns.status'),
      width: 120,
      render: (fixture) => <FixtureStatusChip status={fixture.status} />,
    },
    {
      key: 'sync',
      label: t('fixtures.columns.sync'),
      width: 180,
      render: (fixture) => <SyncStateChip syncState={fixture.syncState} />,
    },
    {
      key: 'provider',
      label: t('fixtures.columns.provider'),
      width: 130,
      render: (fixture) => <ProviderChip provider={fixture.externalProvider} />,
    },
    {
      key: 'actions',
      label: t('fixtures.columns.actions'),
      hideLabel: true,
      width: 136,
      cellSx: { whiteSpace: 'nowrap' },
      render: (fixture) => {
        const actionState = fromFixtureListItem(fixture)

        return (
          <RowActions
            actions={rowActions.map(({ kind, icon, color }) => ({
              key: kind,
              icon,
              color,
              label: t(`fixtures.actions.${kind}`, { name: fixture.name }),
              hint: t(`fixtures.actions.${kind}Hint`),
              isAvailable: canRunFixtureAction(kind, actionState),
              onClick: () => onOpenDialog({ kind, fixture }),
            }))}
          />
        )
      },
    },
  ]

  return (
    <DataTable
      rows={fixtures}
      columns={columns}
      getRowKey={(fixture) => fixture.id}
      isRowMuted={(fixture) => fixture.audit.isDeleted}
      minWidth={TABLE_MIN_WIDTH}
    />
  )
}
