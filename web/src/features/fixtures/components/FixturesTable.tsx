import { type ReactElement } from 'react'
import { useTranslation } from 'react-i18next'
import { createLink } from '@tanstack/react-router'
import { Box, IconButton, Link, Paper, Table, TableBody, TableCell, TableHead, TableRow, Tooltip, Typography } from '@mui/material'
import BlockIcon from '@mui/icons-material/Block'
import DeleteOutlinedIcon from '@mui/icons-material/DeleteOutlined'
import EditIcon from '@mui/icons-material/Edit'
import LockOpenIcon from '@mui/icons-material/LockOpen'

import { FixtureStatusChip } from '@/shared/components/FixtureStatusChip'
import { StatusChip } from '@/shared/components/StatusChip'
import { SyncStateChip } from '@/shared/components/SyncStateChip'
import { visuallyHidden } from '@/shared/styles/visuallyHidden'
import { formatDateTime } from '@/shared/utils/formatters'

import { canRunFixtureAction, fromFixtureListItem } from '../model/fixtureActions'
import { type Fixture, type FixtureDialog, type FixtureDialogKind } from '../model/fixtures.types'
import { ProviderChip } from './ProviderChip'

// Fixed layout: column widths do not depend on the rows of the current page, and long texts are truncated
// instead of wrapping, so every row has the same height. The fixture column takes the remaining width.
const columnWidths = {
  fixture: undefined,
  startDate: 160,
  venue: 180,
  status: 120,
  sync: 180,
  provider: 130,
  actions: 168,
} as const

// Below this width the table scrolls inside its card instead of squeezing the columns.
const TABLE_MIN_WIDTH = 1000

const truncateSx = { overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' } as const

// Sticky header cells need an opaque background and their own divider line, as the rows scroll beneath them.
const headerCellSx = {
  ...truncateSx,
  bgcolor: 'background.default',
  borderBottom: 1,
  borderColor: 'divider',
  typography: 'caption',
  fontWeight: 'fontWeightBold',
  color: 'text.secondary',
  textTransform: 'uppercase',
  letterSpacing: '0.05em',
} as const

const RouterLink = createLink(Link)

interface RowAction {
  kind: FixtureDialogKind
  icon: ReactElement
  color?: 'warning' | 'error'
}

const rowActions: readonly RowAction[] = [
  { kind: 'edit', icon: <EditIcon fontSize="small" /> },
  { kind: 'unlock', icon: <LockOpenIcon fontSize="small" />, color: 'warning' },
  { kind: 'cancel', icon: <BlockIcon fontSize="small" />, color: 'error' },
  { kind: 'delete', icon: <DeleteOutlinedIcon fontSize="small" />, color: 'error' },
]

interface FixturesTableProps {
  fixtures: Fixture[]
  onOpenDialog: (dialog: FixtureDialog) => void
}

export const FixturesTable = ({ fixtures, onOpenDialog }: FixturesTableProps) => {
  const { t } = useTranslation()

  return (
    <Paper
      variant="outlined"
      sx={{ borderRadius: 2, overflow: 'hidden', minHeight: 0, display: 'flex', flexDirection: 'column' }}
    >
      {/* Scrolls in both directions, so the sticky header stays on top of this container rather than the page.
          Positioned, so the visually hidden header stays inside it. */}
      <Box sx={{ flex: 1, minHeight: 0, overflow: 'auto', position: 'relative' }}>
        <Table stickyHeader size="small" sx={{ tableLayout: 'fixed', minWidth: TABLE_MIN_WIDTH }}>
          <colgroup>
            {Object.entries(columnWidths).map(([column, width]) => (
              <col key={column} style={{ width }} />
            ))}
          </colgroup>
          <TableHead>
            <TableRow>
              <TableCell sx={headerCellSx}>{t('fixtures.columns.fixture')}</TableCell>
              <TableCell sx={headerCellSx}>{t('fixtures.columns.startDate')}</TableCell>
              <TableCell sx={headerCellSx}>{t('fixtures.columns.venue')}</TableCell>
              <TableCell sx={headerCellSx}>{t('fixtures.columns.status')}</TableCell>
              <TableCell sx={headerCellSx}>{t('fixtures.columns.sync')}</TableCell>
              <TableCell sx={headerCellSx}>{t('fixtures.columns.provider')}</TableCell>
              <TableCell sx={headerCellSx}>
                <Box component="span" sx={visuallyHidden}>
                  {t('fixtures.columns.actions')}
                </Box>
              </TableCell>
            </TableRow>
          </TableHead>
          <TableBody>
            {fixtures.map((fixture) => {
              const hierarchy = [fixture.sportName, fixture.leagueName, fixture.seasonName].filter(Boolean).join(' · ')
              const actionState = fromFixtureListItem(fixture)

              return (
                <TableRow
                  key={fixture.id}
                  hover
                  sx={{
                    opacity: fixture.audit.isDeleted ? 0.55 : 1,
                    '&:last-of-type td': { borderBottom: 0 },
                  }}
                >
                  <TableCell>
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
                        <Tooltip
                          title={
                            fixture.audit.deletedOn
                              ? t('fixtures.deletedOn', { date: formatDateTime(fixture.audit.deletedOn) })
                              : ''
                          }
                        >
                          <Box component="span" sx={{ flexShrink: 0, display: 'inline-flex' }}>
                            <StatusChip label={t('fixtures.deleted')} color="error" />
                          </Box>
                        </Tooltip>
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
                  </TableCell>
                  <TableCell sx={truncateSx}>{formatDateTime(fixture.startDate)}</TableCell>
                  <TableCell
                    title={fixture.venueName ?? undefined}
                    sx={{ ...truncateSx, color: fixture.venueName ? 'text.primary' : 'text.disabled' }}
                  >
                    {fixture.venueName ?? t('fixtures.noVenue')}
                  </TableCell>
                  <TableCell>
                    <FixtureStatusChip status={fixture.status} />
                  </TableCell>
                  <TableCell>
                    <SyncStateChip syncState={fixture.syncState} />
                  </TableCell>
                  <TableCell>
                    <ProviderChip provider={fixture.externalProvider} />
                  </TableCell>
                  <TableCell sx={{ whiteSpace: 'nowrap' }}>
                    {/* Every action keeps its slot, so the icons line up across rows. */}
                    {rowActions.map(({ kind, icon, color }) =>
                      canRunFixtureAction(kind, actionState) ? (
                        <Tooltip key={kind} title={t(`fixtures.actions.${kind}Hint`)}>
                          <IconButton
                            size="small"
                            aria-label={t(`fixtures.actions.${kind}`, { name: fixture.name })}
                            onClick={() => onOpenDialog({ kind, fixture })}
                            sx={color ? { '&:hover': { color: `${color}.main` } } : undefined}
                          >
                            {icon}
                          </IconButton>
                        </Tooltip>
                      ) : (
                        <IconButton key={kind} size="small" disabled aria-hidden sx={{ visibility: 'hidden' }}>
                          {icon}
                        </IconButton>
                      ),
                    )}
                  </TableCell>
                </TableRow>
              )
            })}
          </TableBody>
        </Table>
      </Box>
    </Paper>
  )
}
