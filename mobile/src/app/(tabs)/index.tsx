import { StyleSheet, View } from 'react-native'

import { AppBrand } from '@/shared/components/AppBrand'
import { ScreenHeader } from '@/shared/components/ScreenHeader'
import { useAppTheme } from '@/shared/theme'

// Landing page – the content comes in a follow-up task.
export default function HomeScreen() {
  const theme = useAppTheme()

  return (
    <View style={[styles.screen, { backgroundColor: theme.colors.background }]}>
      <ScreenHeader title={<AppBrand />} />
    </View>
  )
}

const styles = StyleSheet.create({
  screen: {
    flex: 1,
  },
})
