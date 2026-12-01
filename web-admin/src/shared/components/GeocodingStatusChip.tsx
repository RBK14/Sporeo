// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type ReactElement } from 'react'
import { useTranslation } from 'react-i18next'
import ErrorOutlineIcon from '@mui/icons-material/ErrorOutlineOutlined'
import HourglassEmptyIcon from '@mui/icons-material/HourglassEmpty'
import LocationOffIcon from '@mui/icons-material/LocationOff'
import LocationOnIcon from '@mui/icons-material/LocationOn'

import { type GeocodingStatus, isGeocodingStatus } from '@/shared/model/statuses'
import { type StatusColorKey } from '@/shared/themes'

import { StatusChip } from './StatusChip'

const appearanceByStatus: Record<GeocodingStatus, { color: StatusColorKey; icon: ReactElement }> = {
  Pending: { color: 'info', icon: <HourglassEmptyIcon /> },
  Resolved: { color: 'success', icon: <LocationOnIcon /> },
  NotFound: { color: 'warning', icon: <LocationOffIcon /> },
  Failed: { color: 'error', icon: <ErrorOutlineIcon /> },
}

interface GeocodingStatusChipProps {
  status: string
}

export const GeocodingStatusChip = ({ status }: GeocodingStatusChipProps) => {
  const { t } = useTranslation()

  if (!isGeocodingStatus(status)) {
    return <StatusChip label={status} />
  }

  const { color, icon } = appearanceByStatus[status]

  return <StatusChip label={t(`common.geocodingStatus.${status}`)} color={color} icon={icon} />
}
