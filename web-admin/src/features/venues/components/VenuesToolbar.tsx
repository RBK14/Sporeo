// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useTranslation } from 'react-i18next'
import { Box, Button, Chip, Typography } from '@mui/material'
import AddIcon from '@mui/icons-material/Add'
import WrongLocationOutlinedIcon from '@mui/icons-material/WrongLocationOutlined'

interface VenuesToolbarProps {
  // Unknown until the first page is loaded.
  totalCount: number | undefined
  isNeedsReview: boolean
  onToggleNeedsReview: () => void
  onCreate: () => void
}

// Between the filters and the table: the number of matching venues, the "needs review" shortcut and the create
// action. Always shown, so a venue can be added also when the list is empty or failed to load.
export const VenuesToolbar = ({ totalCount, isNeedsReview, onToggleNeedsReview, onCreate }: VenuesToolbarProps) => {
  const { t } = useTranslation()

  return (
    <Box sx={{ mb: 1, display: 'flex', alignItems: 'center', gap: 2 }}>
      <Chip
        size="small"
        color="error"
        variant={isNeedsReview ? 'filled' : 'outlined'}
        icon={<WrongLocationOutlinedIcon />}
        label={t('venues.needsReview')}
        aria-pressed={isNeedsReview}
        onClick={onToggleNeedsReview}
        sx={{ fontWeight: 'fontWeightBold' }}
      />
      <Typography
        variant="caption"
        role="status"
        sx={{ color: 'text.disabled', fontWeight: 'fontWeightBold', whiteSpace: 'nowrap' }}
      >
        {totalCount !== undefined && t('venues.results', { count: totalCount })}
      </Typography>
      <Box sx={{ flex: 1 }} />
      <Button variant="contained" size="small" disableElevation startIcon={<AddIcon />} onClick={onCreate}>
        {t('venues.create.button')}
      </Button>
    </Box>
  )
}
