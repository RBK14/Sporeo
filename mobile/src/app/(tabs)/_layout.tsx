import { MaterialCommunityIcons } from '@expo/vector-icons'
import { Tabs } from 'expo-router'
import { type ColorValue } from 'react-native'
import { useTranslation } from 'react-i18next'

import { useAppTheme } from '@/shared/theme'

type IconName = keyof typeof MaterialCommunityIcons.glyphMap

interface TabIconProps {
  focused: boolean
  color: ColorValue
  size: number
}

// Filled icon for the active tab, outlined for the rest.
const tabIcon = (active: IconName, inactive: IconName) =>
  function TabIcon({ focused, color, size }: TabIconProps) {
    return <MaterialCommunityIcons name={focused ? active : inactive} color={color} size={size} />
  }

// Bottom navigation. Every screen renders the shared ScreenHeader itself.
export default function TabsLayout() {
  const { t } = useTranslation()
  const theme = useAppTheme()

  return (
    <Tabs
      screenOptions={{
        headerShown: false,
        tabBarActiveTintColor: theme.colors.primary,
        tabBarInactiveTintColor: theme.colors.outline,
        tabBarStyle: { backgroundColor: theme.colors.surface, borderTopColor: theme.colors.outlineVariant },
      }}
    >
      <Tabs.Screen
        name="index"
        options={{ title: t('common.tabs.home'), tabBarIcon: tabIcon('home', 'home-outline') }}
      />
      <Tabs.Screen
        name="nearby"
        options={{
          title: t('common.tabs.nearby'),
          tabBarIcon: tabIcon('map-marker-radius', 'map-marker-radius-outline'),
        }}
      />
      <Tabs.Screen
        name="favorites"
        options={{ title: t('common.tabs.favorites'), tabBarIcon: tabIcon('heart', 'heart-outline') }}
      />
    </Tabs>
  )
}
