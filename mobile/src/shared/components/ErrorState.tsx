import { StyleSheet, View } from 'react-native'
import { Button, Text } from 'react-native-paper'
import { useTranslation } from 'react-i18next'

interface ErrorStateProps {
  onRetry?: () => void
}

export function ErrorState({ onRetry }: ErrorStateProps) {
  const { t } = useTranslation()

  return (
    <View style={styles.container}>
      <Text variant="titleMedium">{t('common.states.errorTitle')}</Text>
      <Text variant="bodyMedium" style={styles.message}>
        {t('common.states.errorMessage')}
      </Text>
      {onRetry && (
        <Button mode="contained" onPress={onRetry}>
          {t('common.states.retry')}
        </Button>
      )}
    </View>
  )
}

const styles = StyleSheet.create({
  container: {
    flex: 1,
    alignItems: 'center',
    justifyContent: 'center',
    gap: 12,
    padding: 24,
  },
  message: {
    textAlign: 'center',
  },
})
