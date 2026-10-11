import { useTranslation } from 'react-i18next'
import { Tooltip } from '@mui/material'

import { StatusChip } from '@/shared/components/StatusChip'

// Marks a section designed ahead of the API – it shows no data yet.
export const ComingSoonChip = () => {
  const { t } = useTranslation()

  return (
    <Tooltip title={t('fixtures.details.comingSoonHint')}>
      <span>
        <StatusChip label={t('fixtures.details.comingSoon')} color="secondary" />
      </span>
    </Tooltip>
  )
}
