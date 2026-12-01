// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { Linking, RefreshControl, ScrollView, StyleSheet, View } from 'react-native'
import { Text } from 'react-native-paper'
import { useTranslation } from 'react-i18next'

import { FixtureCard } from '@/features/fixtures/components/FixtureCard'
import {
  CLOSEST_FIXTURES_DAYS,
  CLOSEST_FIXTURES_RADIUS_KM,
  type ClosestFixturesState,
  useClosestFixtures,
} from '@/features/fixtures/model/useClosestFixtures'
import { AppBrand } from '@/shared/components/AppBrand'
import { EmptyState } from '@/shared/components/EmptyState'
import { ErrorState } from '@/shared/components/ErrorState'
import { LoadingState } from '@/shared/components/LoadingState'
import { OfflineBanner } from '@/shared/components/OfflineBanner'
import { ScreenHeader } from '@/shared/components/ScreenHeader'
import { useAppTheme } from '@/shared/theme'
import { formatDistance } from '@/shared/utils/formatters'

// Landing page: the fixtures closest to the user in the coming days.
// No ViewModel: the screen only renders the state of one hook.
export function HomeScreen() {
  const { t } = useTranslation()
  const theme = useAppTheme()
  const { state, isRefreshing, isRetrying, refresh, requestPermission } = useClosestFixtures()

  const renderContent = (current: ClosestFixturesState) => {
    switch (current.status) {
      case 'loading':
        return <LoadingState />

      case 'no-location': {
        const actions = {
          grant: { message: t('common.location.body'), label: t('common.location.grant'), onPress: requestPermission },
          settings: {
            message: t('common.location.blockedBody'),
            label: t('common.location.openSettings'),
            onPress: () => void Linking.openSettings(),
          },
          retry: { message: t('common.location.unavailableBody'), label: t('common.states.retry'), onPress: refresh },
        }
        const action = actions[current.action]

        return (
          <EmptyState
            icon="map-marker-off-outline"
            title={current.action === 'retry' ? t('common.location.unavailableTitle') : t('common.location.title')}
            message={action.message}
            actionLabel={action.label}
            actionMode="contained"
            onAction={action.onPress}
          />
        )
      }

      case 'error':
        return <ErrorState error={current.error} onRetry={refresh} isRetrying={isRetrying} />

      case 'ready':
        return current.fixtures.length === 0 ? (
          <EmptyState icon="calendar-remove-outline" title={t('home.empty.title')} message={t('home.empty.body')} />
        ) : (
          <View style={styles.list}>
            {current.fixtures.map((fixture) => (
              <FixtureCard key={fixture.id} fixture={fixture} />
            ))}
          </View>
        )
    }
  }

  return (
    <View style={[styles.screen, { backgroundColor: theme.colors.background }]}>
      <ScreenHeader title={<AppBrand />} />
      <OfflineBanner hasData={state.status === 'ready'} />

      <ScrollView
        contentContainerStyle={styles.content}
        refreshControl={<RefreshControl refreshing={isRefreshing} onRefresh={refresh} />}
      >
        <View style={styles.intro}>
          <Text variant="headlineSmall" style={styles.title} accessibilityRole="header">
            {t('home.title')}
          </Text>
          <Text variant="bodySmall" style={{ color: theme.colors.onSurfaceVariant }}>
            {t('home.subtitle', {
              distance: formatDistance(CLOSEST_FIXTURES_RADIUS_KM),
              days: CLOSEST_FIXTURES_DAYS,
            })}
          </Text>
        </View>

        {renderContent(state)}
      </ScrollView>
    </View>
  )
}

const styles = StyleSheet.create({
  screen: {
    flex: 1,
  },
  content: {
    flexGrow: 1,
    paddingHorizontal: 16,
    paddingTop: 16,
    paddingBottom: 24,
  },
  intro: {
    gap: 4,
    marginBottom: 16,
  },
  title: {
    fontSize: 26,
    lineHeight: 30,
    fontWeight: '800',
    letterSpacing: -0.8,
  },
  list: {
    gap: 10,
  },
})
