// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useTranslation } from 'react-i18next'
import { Tooltip } from '@mui/material'

import { StatusChip } from '../StatusChip'

// Marks a section designed ahead of the API – it shows no data yet.
export const ComingSoonChip = () => {
  const { t } = useTranslation()

  return (
    <Tooltip title={t('common.details.comingSoonHint')}>
      <span>
        <StatusChip label={t('common.details.comingSoon')} color="secondary" />
      </span>
    </Tooltip>
  )
}
