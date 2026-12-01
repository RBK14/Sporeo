// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useTranslation } from 'react-i18next'
import { Paper, TablePagination } from '@mui/material'

interface PaginationBarProps {
  // 1-based, as in the API and the URL.
  page: number
  pageSize: number
  totalCount: number
  onPageChange: (page: number) => void
  // The page size selector; left out for a fixed page size (e.g. a table inside a card).
  pageSizeSelect?: {
    options: readonly number[]
    label: string
    onChange: (pageSize: number) => void
  }
}

// MUI counts pages from 0 – the conversion stays inside this component.
export const PaginationBar = ({
  page,
  pageSize,
  totalCount,
  onPageChange,
  pageSizeSelect,
}: PaginationBarProps) => {
  const { t } = useTranslation()
  // Clamped while an out-of-range page is being redirected, which MUI would warn about.
  const lastPageIndex = Math.max(0, Math.ceil(totalCount / pageSize) - 1)

  return (
    <Paper variant="outlined" sx={{ mt: 2, borderRadius: 2 }}>
      <TablePagination
        component="div"
        count={totalCount}
        page={Math.min(page - 1, lastPageIndex)}
        rowsPerPage={pageSize}
        // Without options MUI shows neither the selector nor its label.
        rowsPerPageOptions={pageSizeSelect ? [...pageSizeSelect.options] : []}
        onPageChange={(_, pageIndex) => onPageChange(pageIndex + 1)}
        onRowsPerPageChange={(event) => pageSizeSelect?.onChange(Number(event.target.value))}
        labelRowsPerPage={pageSizeSelect?.label}
        labelDisplayedRows={({ from, to, count }) => t('common.pagination.displayedRows', { from, to, count })}
        getItemAriaLabel={(type) => t(`common.pagination.${type}`)}
        showFirstButton
        showLastButton
      />
    </Paper>
  )
}
