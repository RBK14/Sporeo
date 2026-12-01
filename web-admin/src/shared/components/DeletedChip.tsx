// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useTranslation } from 'react-i18next'
import { Box, Tooltip } from '@mui/material'

import { formatDateTime } from '@/shared/utils/formatters'

import { StatusChip } from './StatusChip'

interface DeletedChipProps {
  // Given by the caller, as the word agrees with the record (e.g. Polish "Usunięte" / "Usunięty").
  label: string
  deletedOn: string | null
}

// Marks a soft-deleted record in a list; the deletion date is shown on hover.
export const DeletedChip = ({ label, deletedOn }: DeletedChipProps) => {
  const { t } = useTranslation()

  return (
    <Tooltip title={deletedOn ? t('common.deletedOn', { date: formatDateTime(deletedOn) }) : ''}>
      <Box component="span" sx={{ flexShrink: 0, display: 'inline-flex' }}>
        <StatusChip label={label} color="error" />
      </Box>
    </Tooltip>
  )
}
