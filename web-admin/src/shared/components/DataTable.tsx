// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type ReactNode } from 'react'
import { Box, Paper, type SxProps, Table, TableBody, TableCell, TableHead, TableRow, type Theme } from '@mui/material'

import { truncateSx } from '@/shared/styles/truncate'
import { visuallyHidden } from '@/shared/styles/visuallyHidden'

export interface DataTableColumn<T> {
  key: string
  label: string
  // Fixed width in px; a column without one takes the remaining width.
  width?: number
  // The label is kept for screen readers only (e.g. an icon-only actions column).
  hideLabel?: boolean
  render: (row: T) => ReactNode
  cellSx?: SxProps<Theme>
}

interface DataTableProps<T> {
  rows: readonly T[]
  columns: readonly DataTableColumn<T>[]
  getRowKey: (row: T) => string
  // Muted rows (e.g. deleted records) stay listed but recede.
  isRowMuted?: (row: T) => boolean
  // Below this width the table scrolls inside its card instead of squeezing the columns.
  minWidth: number
}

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

// List table of the admin pages. Fixed layout: column widths do not depend on the rows of the current page, so long
// texts are truncated by the columns instead of wrapping and every row has the same height.
export const DataTable = <T,>({ rows, columns, getRowKey, isRowMuted, minWidth }: DataTableProps<T>) => (
  <Paper
    variant="outlined"
    sx={{ borderRadius: 2, overflow: 'hidden', minHeight: 0, display: 'flex', flexDirection: 'column' }}
  >
    {/* Scrolls in both directions, so the sticky header stays on top of this container rather than the page.
        Positioned, so the visually hidden header stays inside it. */}
    <Box sx={{ flex: 1, minHeight: 0, overflow: 'auto', position: 'relative' }}>
      <Table stickyHeader size="small" sx={{ tableLayout: 'fixed', minWidth }}>
        <colgroup>
          {columns.map((column) => (
            <col key={column.key} style={{ width: column.width }} />
          ))}
        </colgroup>
        <TableHead>
          <TableRow>
            {columns.map((column) => (
              <TableCell key={column.key} sx={headerCellSx}>
                {column.hideLabel ? (
                  <Box component="span" sx={visuallyHidden}>
                    {column.label}
                  </Box>
                ) : (
                  column.label
                )}
              </TableCell>
            ))}
          </TableRow>
        </TableHead>
        <TableBody>
          {rows.map((row) => (
            <TableRow
              key={getRowKey(row)}
              hover
              sx={{ opacity: isRowMuted?.(row) ? 0.55 : 1, '&:last-of-type td': { borderBottom: 0 } }}
            >
              {columns.map((column) => (
                <TableCell key={column.key} sx={column.cellSx}>
                  {column.render(row)}
                </TableCell>
              ))}
            </TableRow>
          ))}
        </TableBody>
      </Table>
    </Box>
  </Paper>
)
