import { StyleSheet } from 'react-native'
import { Button } from 'react-native-paper'
import { useTranslation } from 'react-i18next'

interface SubmitButtonProps {
  label: string
  onPress: () => void
  isBusy: boolean
  // After a 429: the button waits for Retry-After and says how long.
  retrySecondsLeft: number
}

// The main action of an auth form: busy while the request runs, counting down after a rate limit.
export function SubmitButton({ label, onPress, isBusy, retrySecondsLeft }: SubmitButtonProps) {
  const { t } = useTranslation()
  const isWaiting = retrySecondsLeft > 0

  return (
    <Button
      mode="contained"
      onPress={onPress}
      loading={isBusy}
      disabled={isBusy || isWaiting}
      contentStyle={styles.content}
      labelStyle={styles.label}
    >
      {isWaiting ? t('errors.retryIn', { seconds: retrySecondsLeft }) : label}
    </Button>
  )
}

const styles = StyleSheet.create({
  content: {
    height: 48,
  },
  label: {
    fontWeight: '700',
  },
})
