// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useTranslation } from 'react-i18next'
import { Box, ButtonBase, Typography } from '@mui/material'
import AddPhotoAlternateOutlinedIcon from '@mui/icons-material/AddPhotoAlternateOutlined'
import ImageOutlinedIcon from '@mui/icons-material/ImageOutlined'

import { SectionCard } from '../SectionCard'
import { ComingSoonChip } from './ComingSoonChip'

// Number of empty frames that sketch the gallery layout until the API stores photos.
const PLACEHOLDER_TILES = 3

const tileSx = {
  aspectRatio: '4 / 3',
  borderRadius: 2,
  border: 1,
  borderStyle: 'dashed',
  borderColor: 'divider',
  display: 'flex',
  flexDirection: 'column',
  alignItems: 'center',
  justifyContent: 'center',
  gap: 0.5,
  color: 'text.disabled',
} as const

interface GalleryPlaceholderCardProps {
  // What the photos of this record will show.
  emptyMessage: string
}

// Designed ahead of the API: empty photo frames and a disabled upload tile.
export const GalleryPlaceholderCard = ({ emptyMessage }: GalleryPlaceholderCardProps) => {
  const { t } = useTranslation()

  return (
    <SectionCard title={t('common.details.gallery.title')} subtitle={emptyMessage} action={<ComingSoonChip />}>
      <Box sx={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fill, minmax(140px, 1fr))', gap: 1.5 }}>
        <ButtonBase disabled sx={{ ...tileSx, bgcolor: 'background.default' }}>
          <AddPhotoAlternateOutlinedIcon />
          <Typography variant="caption">{t('common.details.gallery.add')}</Typography>
        </ButtonBase>
        {Array.from({ length: PLACEHOLDER_TILES }, (_, index) => (
          <Box key={index} aria-hidden sx={tileSx}>
            <ImageOutlinedIcon />
          </Box>
        ))}
      </Box>
    </SectionCard>
  )
}
