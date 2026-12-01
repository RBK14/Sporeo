// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useTranslation } from 'react-i18next'
import { createLink } from '@tanstack/react-router'
import { Box, Link, Tooltip, Typography } from '@mui/material'
import DeleteOutlinedIcon from '@mui/icons-material/DeleteOutlined'
import EditIcon from '@mui/icons-material/Edit'
import VisibilityOutlinedIcon from '@mui/icons-material/VisibilityOutlined'

import { DataTable, type DataTableColumn } from '@/shared/components/DataTable'
import { DeletedChip } from '@/shared/components/DeletedChip'
import { ProviderChip } from '@/shared/components/ProviderChip'
import { RowActions } from '@/shared/components/RowActions'
import { truncateSx } from '@/shared/styles/truncate'

import { type Sport, type SportDialog } from '../model/sports.types'

// Below this width the table scrolls inside its card instead of squeezing the columns.
const TABLE_MIN_WIDTH = 660

const RouterLink = createLink(Link)

interface SportsTableProps {
  sports: Sport[]
  onOpenDialog: (dialog: SportDialog) => void
}

export const SportsTable = ({ sports, onOpenDialog }: SportsTableProps) => {
  const { t } = useTranslation()

  // The sport column takes the remaining width.
  const columns: DataTableColumn<Sport>[] = [
    {
      key: 'sport',
      label: t('sports.columns.sport'),
      render: (sport) => (
        <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, minWidth: 0 }}>
          <RouterLink
            to="/sports/$sportId"
            params={{ sportId: sport.id }}
            variant="subtitle2"
            color="textPrimary"
            underline="hover"
            title={sport.name}
            sx={{ ...truncateSx, minWidth: 0 }}
          >
            {sport.name}
          </RouterLink>
          {sport.audit.isDeleted && <DeletedChip label={t('sports.deleted')} deletedOn={sport.audit.deletedOn} />}
        </Box>
      ),
    },
    {
      key: 'leagues',
      label: t('sports.columns.leagues'),
      width: 200,
      cellSx: truncateSx,
      // All leagues, then the monitored ones after an eye icon (the label is in its tooltip).
      render: (sport) => {
        const monitoredLabel = t('sports.monitoredCount', { count: sport.monitoredLeaguesCount })

        return (
          <Box sx={{ display: 'flex', alignItems: 'center', gap: 1.5 }}>
            {sport.leaguesCount}
            <Tooltip title={monitoredLabel}>
              <Box
                component="span"
                aria-label={monitoredLabel}
                sx={{ display: 'inline-flex', alignItems: 'center', gap: 0.5, color: 'text.disabled' }}
              >
                <VisibilityOutlinedIcon aria-hidden sx={{ fontSize: 16 }} />
                {sport.monitoredLeaguesCount}
              </Box>
            </Tooltip>
          </Box>
        )
      },
    },
    {
      key: 'active',
      label: t('sports.columns.active'),
      width: 100,
      render: (sport) => {
        const isActive = sport.monitoredLeaguesCount > 0

        return (
          <Tooltip title={t('sports.activeHint')}>
            <Typography
              variant="body2"
              component="span"
              sx={{ fontWeight: 'fontWeightBold', color: isActive ? 'success.dark' : 'text.disabled' }}
            >
              {isActive ? t('common.yes') : t('common.no')}
            </Typography>
          </Tooltip>
        )
      },
    },
    {
      key: 'provider',
      label: t('sports.columns.provider'),
      width: 140,
      render: (sport) => <ProviderChip provider={sport.externalProvider} />,
    },
    {
      key: 'actions',
      label: t('sports.columns.actions'),
      hideLabel: true,
      width: 96,
      cellSx: { whiteSpace: 'nowrap' },
      // Deleted sports cannot be changed.
      render: (sport) => (
        <RowActions
          actions={[
            {
              key: 'edit',
              icon: <EditIcon fontSize="small" />,
              label: t('sports.actions.edit', { name: sport.name }),
              hint: t('sports.actions.editHint'),
              isAvailable: !sport.audit.isDeleted,
              onClick: () => onOpenDialog({ kind: 'edit', sport }),
            },
            {
              key: 'delete',
              icon: <DeleteOutlinedIcon fontSize="small" />,
              color: 'error',
              label: t('sports.actions.delete', { name: sport.name }),
              hint: t('sports.actions.deleteHint'),
              isAvailable: !sport.audit.isDeleted,
              onClick: () => onOpenDialog({ kind: 'delete', sport }),
            },
          ]}
        />
      ),
    },
  ]

  return (
    <DataTable
      rows={sports}
      columns={columns}
      getRowKey={(sport) => sport.id}
      isRowMuted={(sport) => sport.audit.isDeleted}
      minWidth={TABLE_MIN_WIDTH}
    />
  )
}
