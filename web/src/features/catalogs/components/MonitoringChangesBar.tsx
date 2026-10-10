import { useTranslation } from 'react-i18next'
import { Alert, Box, Button, Typography } from '@mui/material'

import { type SaveErrorKind } from '../model/useCatalogViewModel'

interface MonitoringChangesBarProps {
  count: number
  isSaving: boolean
  errorKind?: SaveErrorKind
  onDiscard: () => void
  onSave: () => void
}

// Sticks to the bottom of the scrolling content, so it never overlaps the sidebar.
export const MonitoringChangesBar = ({ count, isSaving, errorKind, onDiscard, onSave }: MonitoringChangesBarProps) => {
  const { t } = useTranslation()

  return (
    <Box
      role="region"
      aria-label={t('catalog.changes', { count })}
      sx={{
        position: 'sticky',
        bottom: 16,
        zIndex: 'appBar',
        mt: 3,
        px: 3,
        py: 1.5,
        borderRadius: 2,
        boxShadow: 6,
        bgcolor: 'navigation.background',
        color: 'common.white',
        display: 'flex',
        alignItems: 'center',
        flexWrap: 'wrap',
        gap: 2,
      }}
    >
      <Typography sx={{ fontWeight: 'fontWeightBold', flex: 1 }}>{t('catalog.changes', { count })}</Typography>
      {errorKind && (
        <Alert severity="error" variant="filled" sx={{ py: 0 }}>
          {t(errorKind === 'conflict' ? 'catalog.saveConflict' : 'catalog.saveError')}
        </Alert>
      )}
      <Button color="inherit" onClick={onDiscard} disabled={isSaving}>
        {t('catalog.discard')}
      </Button>
      <Button variant="contained" disableElevation onClick={onSave} loading={isSaving}>
        {t('catalog.save')}
      </Button>
    </Box>
  )
}
