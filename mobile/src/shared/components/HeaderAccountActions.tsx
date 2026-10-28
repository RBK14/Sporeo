import { type Href, router } from 'expo-router'
import { StyleSheet, View } from 'react-native'
import { Avatar, IconButton, TouchableRipple } from 'react-native-paper'
import { useTranslation } from 'react-i18next'

import { authHrefs } from '@/features/auth/model/authRoutes'
import { useAuthStore } from '@/features/auth/stores/authStore'
import { useAppTheme } from '@/shared/theme'

const BELL_ICON_SIZE = 26
// Built as unknown: the generated typed routes do not reliably list the app routes.
const NOTIFICATIONS_HREF: unknown = '/notifications'
const PROFILE_HREF: unknown = '/profile'

// Right side of the app header: notifications (signed in only) and the avatar – the profile when signed in, the
// sign-in otherwise.
export function HeaderAccountActions() {
  const { t } = useTranslation()
  const theme = useAppTheme()
  const controlSize = theme.custom.size.headerControl
  const isSignedIn = useAuthStore((state) => state.status === 'authenticated')

  return (
    <View style={styles.actions}>
      {isSignedIn && (
        <IconButton
          icon="bell-outline"
          onPress={() => router.push(NOTIFICATIONS_HREF as Href)}
          size={BELL_ICON_SIZE}
          accessibilityLabel={t('common.header.notifications')}
          style={[styles.bell, { width: controlSize, height: controlSize }]}
        />
      )}
      <TouchableRipple
        onPress={() => router.push(isSignedIn ? (PROFILE_HREF as Href) : authHrefs.signIn)}
        borderless
        accessibilityRole="button"
        accessibilityLabel={t('common.header.profile')}
        style={{ borderRadius: controlSize / 2 }}
      >
        {/* Brand-filled when signed in, neutral for a guest – as in the design. */}
        <Avatar.Icon
          icon="account"
          size={controlSize}
          color={isSignedIn ? theme.colors.onPrimary : theme.colors.onSurfaceVariant}
          style={{ backgroundColor: isSignedIn ? theme.colors.primary : theme.colors.surfaceVariant }}
        />
      </TouchableRipple>
    </View>
  )
}

const styles = StyleSheet.create({
  actions: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 6,
  },
  bell: {
    margin: 0,
  },
})
