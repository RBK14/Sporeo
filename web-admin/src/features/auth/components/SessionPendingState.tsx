// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useTranslation } from 'react-i18next'

import { LoadingState } from '@/shared/components/LoadingState'

// Shown while a route guard waits for the stored session to be restored.
export const SessionPendingState = () => {
  const { t } = useTranslation()
  return <LoadingState label={t('common.states.loading')} />
}
