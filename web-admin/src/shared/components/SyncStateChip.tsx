// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type ReactElement } from 'react'
import { useTranslation } from 'react-i18next'
import CloudOffIcon from '@mui/icons-material/CloudOff'
import LockIcon from '@mui/icons-material/Lock'
import SyncIcon from '@mui/icons-material/Sync'

import { type SyncState, isSyncState } from '@/shared/model/statuses'
import { type StatusColorKey } from '@/shared/themes'

import { StatusChip } from './StatusChip'

const appearanceBySyncState: Record<SyncState, { color: StatusColorKey; icon: ReactElement }> = {
  Synced: { color: 'success', icon: <SyncIcon /> },
  ManuallyLocked: { color: 'warning', icon: <LockIcon /> },
  LocalOnly: { color: 'info', icon: <CloudOffIcon /> },
}

interface SyncStateChipProps {
  syncState: string
}

export const SyncStateChip = ({ syncState }: SyncStateChipProps) => {
  const { t } = useTranslation()

  if (!isSyncState(syncState)) {
    return <StatusChip label={syncState} />
  }

  const { color, icon } = appearanceBySyncState[syncState]

  return <StatusChip label={t(`common.syncState.${syncState}`)} color={color} icon={icon} />
}
