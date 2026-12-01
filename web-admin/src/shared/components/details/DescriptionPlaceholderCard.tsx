// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useTranslation } from 'react-i18next'
import { Box, Typography } from '@mui/material'
import NotesIcon from '@mui/icons-material/Notes'

import { SectionCard } from '../SectionCard'
import { ComingSoonChip } from './ComingSoonChip'

interface DescriptionPlaceholderCardProps {
  // What the description of this record will contain.
  emptyMessage: string
}

// Designed ahead of the API: records have no description yet, so only the empty state is shown.
export const DescriptionPlaceholderCard = ({ emptyMessage }: DescriptionPlaceholderCardProps) => {
  const { t } = useTranslation()

  return (
    <SectionCard title={t('common.details.description.title')} action={<ComingSoonChip />}>
      <Box
        sx={{
          display: 'flex',
          alignItems: 'center',
          gap: 2,
          p: 2.5,
          border: 1,
          borderStyle: 'dashed',
          borderColor: 'divider',
          borderRadius: 2,
          bgcolor: 'background.default',
        }}
      >
        <NotesIcon aria-hidden sx={{ color: 'text.disabled', fontSize: 32, flexShrink: 0 }} />
        <Typography variant="body2" sx={{ color: 'text.secondary' }}>
          {emptyMessage}
        </Typography>
      </Box>
    </SectionCard>
  )
}
