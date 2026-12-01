// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useTranslation } from 'react-i18next'

import { type ApiError } from '@/shared/api/apiError'
import { getErrorMessage } from '@/shared/i18n/errorMessage'
import { ConfirmDialog } from '@/shared/components/ConfirmDialog'

import { type Sport } from '../model/sports.types'

interface SportDeleteDialogProps {
  sport: Sport
  isPending: boolean
  error?: ApiError
  onClose: () => void
  onConfirm: () => void
}

// Confirms the soft-delete of a sport, which cascades to its leagues, seasons and fixtures.
export const SportDeleteDialog = ({ sport, isPending, error, onClose, onConfirm }: SportDeleteDialogProps) => {
  const { t } = useTranslation()

  const consequences = [
    t('sports.confirm.delete.leagues', { count: sport.leaguesCount }),
    t('sports.confirm.delete.seasonsAndFixtures'),
    sport.externalProvider && t('sports.confirm.delete.syncWontRestore'),
  ].filter((consequence) => typeof consequence === 'string')

  return (
    <ConfirmDialog
      title={t('sports.confirm.delete.title')}
      message={t('sports.confirm.delete.message', { name: sport.name })}
      consequences={consequences}
      note={t('sports.confirm.delete.softDelete')}
      color="error"
      errorMessage={error && getErrorMessage(t, error)}
      backLabel={t('sports.confirm.back')}
      confirmLabel={t('sports.confirm.delete.confirm')}
      isPending={isPending}
      onClose={onClose}
      onConfirm={onConfirm}
    />
  )
}
