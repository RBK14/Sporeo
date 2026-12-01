// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useTranslation } from 'react-i18next'
import { Chip, Tooltip, Typography } from '@mui/material'

import { type ExternalProviderResponse } from '@/shared/api/generated/models'

interface ProviderChipProps {
  provider: ExternalProviderResponse | null
}

// Outlined, so it reads as an origin label rather than a status. A record without a provider gets plain muted text,
// like a fixture without a venue – it is the absence of a provider, not another one.
export const ProviderChip = ({ provider }: ProviderChipProps) => {
  const { t } = useTranslation()

  if (!provider) {
    return (
      <Typography variant="body2" component="span" sx={{ color: 'text.disabled' }}>
        {t('common.provider.none')}
      </Typography>
    )
  }

  return (
    <Tooltip title={t('common.provider.id', { id: provider.id })}>
      <Chip
        size="small"
        variant="outlined"
        label={provider.displayName}
        sx={{
          typography: 'caption',
          fontWeight: 'fontWeightBold',
          height: 22,
          maxWidth: '100%',
          borderColor: 'info.main',
          color: 'info.dark',
        }}
      />
    </Tooltip>
  )
}
