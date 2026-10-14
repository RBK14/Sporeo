import { StyleSheet, View } from 'react-native'
import { Button, FAB, ProgressBar } from 'react-native-paper'
import { useSafeAreaInsets } from 'react-native-safe-area-context'
import { useTranslation } from 'react-i18next'

import { ErrorState } from '@/shared/components/ErrorState'
import { LocationPermissionGate } from '@/shared/components/LocationPermissionGate'
import { type Coordinates } from '@/shared/hooks/useDeviceLocation'
import { useAppTheme } from '@/shared/theme'

import { FixtureSelectionPanel } from '../components/FixtureSelectionPanel'
import { FixturesHeader } from '../components/FixturesHeader'
import { FixturesMap } from '../components/FixturesMap'
import { useFixturesMapViewModel } from '../model/useFixturesMapViewModel'

export function FixturesMapScreen() {
  return (
    <LocationPermissionGate>{(position) => <FixturesMapContent devicePosition={position} />}</LocationPermissionGate>
  )
}

function FixturesMapContent({ devicePosition }: { devicePosition: Coordinates }) {
  const { t } = useTranslation()
  const theme = useAppTheme()
  const insets = useSafeAreaInsets()
  const vm = useFixturesMapViewModel(devicePosition)
  const hasSelection = vm.selectedFixtures.length > 0
  // Without the panel the map reaches the gesture bar.
  const recenterBottom = hasSelection ? 16 : insets.bottom + 24

  return (
    <View style={styles.screen}>
      <FixturesHeader view="map" filtersState={vm.filtersState} />

      <View style={styles.mapArea}>
        <View style={styles.map}>
          <FixturesMap
            featureCollection={vm.featureCollection}
            selectedIds={vm.selectedIds}
            initialViewState={vm.initialViewState}
            mapRef={vm.mapRef}
            sourceRef={vm.sourceRef}
            cameraRef={vm.cameraRef}
            onPress={(point, lngLat) => void vm.pressMap(point, lngLat)}
            onRegionDidChange={vm.changeRegion}
          />

          {(vm.isPending || vm.isLoadingMore) && <ProgressBar indeterminate style={styles.progress} />}

          {vm.isAreaChanged && (
            <Button
              mode="elevated"
              icon="magnify"
              onPress={vm.searchThisArea}
              style={styles.searchArea}
              buttonColor={theme.colors.surface}
            >
              {t('fixtures.map.searchArea')}
            </Button>
          )}

          {vm.canRecenter && (
            <FAB
              icon="crosshairs-gps"
              size="small"
              onPress={vm.recenter}
              accessibilityLabel={t('fixtures.map.myLocation')}
              style={[styles.recenter, { bottom: recenterBottom, backgroundColor: theme.colors.surface }]}
              color={theme.colors.primary}
            />
          )}

          {vm.isError && (
            <View style={[styles.errorOverlay, { backgroundColor: theme.colors.background }]}>
              <ErrorState onRetry={vm.refetch} />
            </View>
          )}
        </View>

        {hasSelection && (
          // Keyed by the selection, so every new tap starts collapsed.
          <FixtureSelectionPanel
            key={vm.selectedIds.join(',')}
            fixtures={vm.selectedFixtures}
            onClose={vm.clearSelection}
          />
        )}
      </View>
    </View>
  )
}

const styles = StyleSheet.create({
  screen: {
    flex: 1,
  },
  mapArea: {
    flex: 1,
  },
  // Takes whatever the selection panel (one or two cards) leaves.
  map: {
    flex: 1,
  },
  progress: {
    position: 'absolute',
    top: 0,
    left: 0,
    right: 0,
  },
  searchArea: {
    position: 'absolute',
    top: 12,
    alignSelf: 'center',
  },
  recenter: {
    position: 'absolute',
    right: 16,
  },
  errorOverlay: {
    ...StyleSheet.absoluteFill,
    opacity: 0.96,
  },
})
