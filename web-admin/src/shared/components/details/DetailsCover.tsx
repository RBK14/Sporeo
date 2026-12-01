// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type ReactElement } from 'react'
import { useTranslation } from 'react-i18next'
import { Box, Button, Tooltip } from '@mui/material'
import AddPhotoAlternateOutlinedIcon from '@mui/icons-material/AddPhotoAlternateOutlined'

interface DetailsCoverProps {
  // Placeholder icon of the record type, shown on the gradient.
  icon: ReactElement
  // Faded, e.g. for a deleted record.
  isMuted?: boolean
}

// Cover photo band at the top of a details page hero. A placeholder until the API stores photos: a gradient with the
// record type icon and a disabled upload button.
export const DetailsCover = ({ icon, isMuted = false }: DetailsCoverProps) => {
  const { t } = useTranslation()

  return (
    <Box
      sx={{
        position: 'relative',
        height: { xs: 120, md: 168 },
        display: 'flex',
        alignItems: 'center',
        justifyContent: 'center',
        background: (theme) => theme.palette.brand.gradient,
        opacity: isMuted ? 0.5 : 1,
        '& > svg': { fontSize: 72, color: 'common.white', opacity: 0.35 },
      }}
    >
      {icon}
      <Tooltip title={t('common.details.comingSoonHint')}>
        <Box component="span" sx={{ position: 'absolute', right: 12, bottom: 12 }}>
          <Button
            size="small"
            variant="contained"
            color="inherit"
            disableElevation
            disabled
            startIcon={<AddPhotoAlternateOutlinedIcon />}
            sx={{ bgcolor: 'background.paper', '&.Mui-disabled': { bgcolor: 'background.paper', opacity: 0.85 } }}
          >
            {t('common.details.cover.add')}
          </Button>
        </Box>
      </Tooltip>
    </Box>
  )
}
