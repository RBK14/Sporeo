import { useTranslation } from 'react-i18next'
import { Paper, TablePagination } from '@mui/material'

interface PaginationBarProps {
  // 1-based, as in the API and the URL.
  page: number
  pageSize: number
  pageSizeOptions: readonly number[]
  totalCount: number
  labelRowsPerPage: string
  onPageChange: (page: number) => void
  onPageSizeChange: (pageSize: number) => void
}

// MUI counts pages from 0 – the conversion stays inside this component.
export const PaginationBar = ({
  page,
  pageSize,
  pageSizeOptions,
  totalCount,
  labelRowsPerPage,
  onPageChange,
  onPageSizeChange,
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
        rowsPerPageOptions={[...pageSizeOptions]}
        onPageChange={(_, pageIndex) => onPageChange(pageIndex + 1)}
        onRowsPerPageChange={(event) => onPageSizeChange(Number(event.target.value))}
        labelRowsPerPage={labelRowsPerPage}
        labelDisplayedRows={({ from, to, count }) => t('common.pagination.displayedRows', { from, to, count })}
        getItemAriaLabel={(type) => t(`common.pagination.${type}`)}
        showFirstButton
        showLastButton
      />
    </Paper>
  )
}
