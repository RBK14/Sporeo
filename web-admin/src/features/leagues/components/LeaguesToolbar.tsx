// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useTranslation } from 'react-i18next'
import { Box, Button, Typography } from '@mui/material'
import AddIcon from '@mui/icons-material/Add'

interface LeaguesToolbarProps {
  // Unknown until the first page is loaded.
  totalCount: number | undefined
  onCreate: () => void
}

// Between the filters and the table: the number of matching leagues and the create action. Always shown, so a league
// can be added also when the list is empty or failed to load.
export const LeaguesToolbar = ({ totalCount, onCreate }: LeaguesToolbarProps) => {
  const { t } = useTranslation()

  return (
    <Box sx={{ mb: 1, display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: 2 }}>
      <Typography
        variant="caption"
        role="status"
        sx={{ color: 'text.disabled', fontWeight: 'fontWeightBold', whiteSpace: 'nowrap' }}
      >
        {totalCount !== undefined && t('leagues.results', { count: totalCount })}
      </Typography>
      <Button variant="contained" size="small" disableElevation startIcon={<AddIcon />} onClick={onCreate}>
        {t('leagues.create.button')}
      </Button>
    </Box>
  )
}
