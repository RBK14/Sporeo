import { useTranslation } from 'react-i18next'
import { Box, Typography } from '@mui/material'
import NotesIcon from '@mui/icons-material/Notes'

import { SectionCard } from '@/shared/components/SectionCard'

import { ComingSoonChip } from './ComingSoonChip'

// Designed ahead of the API: the fixture has no description yet, so only the empty state is shown.
export const FixtureDescriptionCard = () => {
  const { t } = useTranslation()

  return (
    <SectionCard title={t('fixtures.details.description.title')} action={<ComingSoonChip />}>
      <Box
        sx={{
          display: 'flex',
          alignItems: 'center',
          gap: 2,
          p: 2.5,
          border: 1,
          borderStyle: 'dashed',
          borderColor: 'divider',
          borderRadius: 2,
          bgcolor: 'background.default',
        }}
      >
        <NotesIcon aria-hidden sx={{ color: 'text.disabled', fontSize: 32, flexShrink: 0 }} />
        <Typography variant="body2" sx={{ color: 'text.secondary' }}>
          {t('fixtures.details.description.empty')}
        </Typography>
      </Box>
    </SectionCard>
  )
}
