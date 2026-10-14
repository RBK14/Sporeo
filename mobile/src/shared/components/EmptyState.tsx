import { StyleSheet, View } from 'react-native'
import { Button, Text } from 'react-native-paper'
import { useTranslation } from 'react-i18next'

import { useAppTheme } from '@/shared/theme'

interface EmptyStateProps {
  title?: string
  message?: string
  actionLabel?: string
  onAction?: () => void
}

export function EmptyState({ title, message, actionLabel, onAction }: EmptyStateProps) {
  const { t } = useTranslation()
  const theme = useAppTheme()

  return (
    <View style={styles.container}>
      <Text variant={title ? 'titleMedium' : 'bodyMedium'}>{title ?? t('common.states.empty')}</Text>
      {message && (
        <Text variant="bodyMedium" style={[styles.message, { color: theme.colors.onSurfaceVariant }]}>
          {message}
        </Text>
      )}
      {actionLabel && onAction && (
        <Button mode="outlined" onPress={onAction}>
          {actionLabel}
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
    gap: 8,
    padding: 24,
  },
  message: {
    textAlign: 'center',
    marginBottom: 8,
  },
})
