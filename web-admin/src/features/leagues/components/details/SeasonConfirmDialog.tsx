// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useTranslation } from 'react-i18next'

import { type ApiError } from '@/shared/api/apiError'
import { getErrorMessage } from '@/shared/i18n/errorMessage'
import { ConfirmDialog } from '@/shared/components/ConfirmDialog'

import { type LeagueDetails, type LeagueSeason, type SeasonCommand } from '../../model/leagues.types'

interface SeasonConfirmDialogProps {
  command: SeasonCommand
  season: LeagueSeason
  league: LeagueDetails
  isPending: boolean
  error?: ApiError
  onClose: () => void
  onConfirm: () => void
}

// Confirms a season command: making it the current season of the league, or its soft-delete (which cascades to its
// fixtures).
export const SeasonConfirmDialog = ({
  command,
  season,
  league,
  isPending,
  error,
  onClose,
  onConfirm,
}: SeasonConfirmDialogProps) => {
  const { t } = useTranslation()
  const isDelete = command === 'delete'
  const currentSeason = league.seasons.find((other) => other.isCurrent && other.id !== season.id)
  const provider = league.externalProvider?.displayName

  // Only the consequences that apply are listed.
  const consequences = (
    isDelete
      ? [
          t('leagues.seasons.confirm.delete.fixtures', { count: season.fixturesCount }),
          season.isCurrent && t('leagues.seasons.confirm.delete.wasCurrent'),
          // Synchronization skips deleted season names, so a provider-linked league never gets the season back.
          provider && t('leagues.seasons.confirm.delete.syncWontRestore'),
        ]
      : [
          currentSeason && t('leagues.seasons.confirm.setCurrent.replaces', { name: currentSeason.name }),
          provider && t('leagues.seasons.confirm.setCurrent.syncMayOverride', { provider }),
        ]
  ).filter((consequence) => typeof consequence === 'string')

  return (
    <ConfirmDialog
      title={t(`leagues.seasons.confirm.${command}.title`)}
      message={t(`leagues.seasons.confirm.${command}.message`, { name: season.name })}
      consequences={consequences}
      note={isDelete ? t('leagues.seasons.confirm.delete.softDelete') : undefined}
      color={isDelete ? 'error' : 'primary'}
      errorMessage={error && getErrorMessage(t, error)}
      backLabel={t('leagues.seasons.confirm.back')}
      confirmLabel={t(`leagues.seasons.confirm.${command}.confirm`)}
      isPending={isPending}
      onClose={onClose}
      onConfirm={onConfirm}
    />
  )
}
