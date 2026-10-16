import { Snackbar } from 'react-native-paper'
import { useSafeAreaInsets } from 'react-native-safe-area-context'
import { useTranslation } from 'react-i18next'

interface MapsUnavailableSnackbarProps {
  visible: boolean
  onDismiss: () => void
}

// Told when Navigate found no app able to open the directions (see useDirections).
export function MapsUnavailableSnackbar({ visible, onDismiss }: MapsUnavailableSnackbarProps) {
  const { t } = useTranslation()
  const insets = useSafeAreaInsets()

  return (
    <Snackbar visible={visible} onDismiss={onDismiss} wrapperStyle={{ bottom: insets.bottom }}>
      {t('common.errors.mapsUnavailable')}
    </Snackbar>
  )
}
