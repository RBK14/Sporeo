// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useTranslation } from 'react-i18next'

import { type ApiError } from '@/shared/api/apiError'
import { getErrorMessage } from '@/shared/i18n/errorMessage'
import { ConfirmDialog } from '@/shared/components/ConfirmDialog'

import { type LeagueCommand, type LeagueDialogTarget } from '../model/leagues.types'

// Monitoring is turned on without a warning; turning it off, unlocking and deleting are confirmed with one.
const colorByCommand: Record<LeagueCommand, 'primary' | 'warning' | 'error'> = {
  monitor: 'primary',
  unmonitor: 'warning',
  unlock: 'warning',
  delete: 'error',
}

interface LeagueConfirmDialogProps {
  command: LeagueCommand
  league: LeagueDialogTarget
  isPending: boolean
  error?: ApiError
  onClose: () => void
  onConfirm: () => void
}

// Confirms a command sent without a body: monitoring on or off, return to synchronization or soft-delete (which
// cascades to the seasons and fixtures of the league).
export const LeagueConfirmDialog = ({ command, league, isPending, error, onClose, onConfirm }: LeagueConfirmDialogProps) => {
  const { t } = useTranslation()
  const isDelete = command === 'delete'

  const consequences = isDelete
    ? [
        t('leagues.confirm.delete.seasons', { count: league.seasonsCount }),
        league.isMonitored && t('leagues.confirm.delete.monitoringStops'),
        league.externalProvider && t('leagues.confirm.delete.syncWontRestore'),
      ].filter((consequence) => typeof consequence === 'string')
    : []

  return (
    <ConfirmDialog
      title={t(`leagues.confirm.${command}.title`)}
      message={t(`leagues.confirm.${command}.message`, { name: league.name, provider: league.externalProvider?.displayName ?? '' })}
      consequences={consequences}
      note={isDelete ? t('leagues.confirm.delete.softDelete') : undefined}
      color={colorByCommand[command]}
      errorMessage={error && getErrorMessage(t, error)}
      backLabel={t('leagues.confirm.back')}
      confirmLabel={t(`leagues.confirm.${command}.confirm`)}
      isPending={isPending}
      onClose={onClose}
      onConfirm={onConfirm}
    />
  )
}
