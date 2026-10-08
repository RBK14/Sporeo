import { useTranslation } from 'react-i18next'
import { Box } from '@mui/material'

import { StatTile } from '@/shared/components/StatTile'
import { formatNumber } from '@/shared/utils/formatters'

import { type DashboardCounters } from '../model/dashboard.types'
import { dashboardTiles } from './dashboardTiles'

interface DashboardCountersGridProps {
  counters: DashboardCounters
}

export const DashboardCountersGrid = ({ counters }: DashboardCountersGridProps) => {
  const { t } = useTranslation()

  return (
    <Box
      sx={{
        display: 'grid',
        gridTemplateColumns: { xs: '1fr', sm: 'repeat(2, 1fr)', lg: 'repeat(4, 1fr)' },
        // Equal row heights even when a long label wraps.
        gridAutoRows: '1fr',
        gap: 2,
      }}
    >
      {dashboardTiles.map(({ counter, Icon, color }) => (
        <StatTile
          key={counter}
          label={t(`dashboard.counters.${counter}`)}
          value={formatNumber(counters[counter])}
          icon={<Icon />}
          color={color}
        />
      ))}
    </Box>
  )
}
