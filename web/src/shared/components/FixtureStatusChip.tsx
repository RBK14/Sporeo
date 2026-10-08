import { useTranslation } from 'react-i18next'

import { type FixtureStatus, isFixtureStatus } from '@/shared/model/statuses'
import { type StatusColorKey } from '@/shared/themes'

import { StatusChip } from './StatusChip'

const colorByStatus: Record<FixtureStatus, StatusColorKey> = {
  Scheduled: 'info',
  Finished: 'success',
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
