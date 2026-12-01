// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { router } from 'expo-router'
import { useTranslation } from 'react-i18next'

import { ComingSoon } from '@/shared/components/ComingSoon'

export default function NotificationsScreen() {
  const { t } = useTranslation()

  return (
    <ComingSoon
      icon="bell-outline"
      title={t('common.comingSoon.notificationsTitle')}
      description={t('common.comingSoon.notifications')}
      onBack={router.back}
    />
  )
}
