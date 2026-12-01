// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useTranslation } from 'react-i18next'

import { type ApiError } from '@/shared/api/apiError'
import { getErrorMessage } from '@/shared/i18n/errorMessage'
import { ConfirmDialog } from '@/shared/components/ConfirmDialog'

import { type VenueCommand, type VenueDialogTarget } from '../model/venues.types'

// A geocoding retry is sent without a warning; unlocking and deleting are confirmed with one.
const colorByCommand: Record<VenueCommand, 'primary' | 'warning' | 'error'> = {
  retryGeocoding: 'primary',
  unlock: 'warning',
  delete: 'error',
}

interface VenueConfirmDialogProps {
  command: VenueCommand
  venue: VenueDialogTarget
  isPending: boolean
  error?: ApiError
  onClose: () => void
  onConfirm: () => void
}

// Confirms a command sent without a form: another geocoding attempt, return to synchronization or soft-delete (which
// removes the venue from fixtures that have not taken place yet).
export const VenueConfirmDialog = ({ command, venue, isPending, error, onClose, onConfirm }: VenueConfirmDialogProps) => {
  const { t } = useTranslation()
  const isDelete = command === 'delete'

  const consequences = isDelete
    ? [
        t('venues.confirm.delete.fixtures', { count: venue.fixturesCount }),
        venue.externalProvider && t('venues.confirm.delete.syncWontRestore'),
      ].filter((consequence) => typeof consequence === 'string')
    : []

  return (
    <ConfirmDialog
      title={t(`venues.confirm.${command}.title`)}
      message={t(`venues.confirm.${command}.message`, { name: venue.name, provider: venue.externalProvider?.displayName ?? '' })}
      consequences={consequences}
      note={isDelete ? t('venues.confirm.delete.softDelete') : undefined}
      color={colorByCommand[command]}
      errorMessage={error && getErrorMessage(t, error)}
      backLabel={t('venues.confirm.back')}
      confirmLabel={t(`venues.confirm.${command}.confirm`)}
      isPending={isPending}
      onClose={onClose}
      onConfirm={onConfirm}
    />
  )
}
