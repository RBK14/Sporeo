// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useTranslation } from 'react-i18next'
import ConstructionIcon from '@mui/icons-material/Construction'

import { PagePlaceholder } from './PagePlaceholder'

// Placeholder for sections that already have a route and a nav entry but no page yet.
export const ComingSoonPage = () => {
  const { t } = useTranslation()

  return (
    <PagePlaceholder
      icon={ConstructionIcon}
      title={t('layout.comingSoon.title')}
      message={t('layout.comingSoon.message')}
    />
  )
}
