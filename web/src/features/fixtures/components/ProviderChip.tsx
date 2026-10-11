import { useTranslation } from 'react-i18next'
import { Chip, Tooltip } from '@mui/material'

import { type ExternalProviderResponse } from '@/shared/api/generated/models'

interface ProviderChipProps {
  provider: ExternalProviderResponse | null
}

// Outlined, so it reads as an origin label rather than a status. Records without a provider were created locally.
export const ProviderChip = ({ provider }: ProviderChipProps) => {
  const { t } = useTranslation()

  return (
    <Tooltip title={provider ? t('fixtures.provider.id', { id: provider.id }) : t('fixtures.provider.localHint')}>
      <Chip
        size="small"
        variant="outlined"
        label={provider?.name ?? t('fixtures.provider.local')}
        sx={{
          typography: 'caption',
          fontWeight: 'fontWeightBold',
          height: 22,
          maxWidth: '100%',
          borderColor: provider ? 'info.main' : 'divider',
          color: provider ? 'info.dark' : 'text.secondary',
        }}
      />
    </Tooltip>
  )
}
