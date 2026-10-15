import { useTranslation } from 'react-i18next'

import { type FixtureStatus, isFixtureStatus } from '@/shared/model/statuses'

import { StatusChip, type StatusChipColor } from './StatusChip'

// A finished fixture needs no attention, so it stays neutral.
const colorByStatus: Record<FixtureStatus, StatusChipColor> = {
  Scheduled: 'info',
  Live: 'success',
  Finished: 'neutral',
  Postponed: 'warning',
  Cancelled: 'error',
}

interface FixtureStatusChipProps {
  status: string
}

export const FixtureStatusChip = ({ status }: FixtureStatusChipProps) => {
  const { t } = useTranslation()

  if (!isFixtureStatus(status)) {
    return <StatusChip label={status} />
  }

  return <StatusChip label={t(`common.fixtureStatus.${status}`)} color={colorByStatus[status]} />
}
