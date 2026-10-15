import { StyleSheet, View } from 'react-native'
import { Button, ProgressBar } from 'react-native-paper'
import { useTranslation } from 'react-i18next'

import { ErrorState } from '@/shared/components/ErrorState'
import { LocationPermissionGate } from '@/shared/components/LocationPermissionGate'
import { type Coordinates } from '@/shared/hooks/useDeviceLocation'
import { useAppTheme } from '@/shared/theme'

import { FixtureSelectionPanel } from '../components/FixtureSelectionPanel'
import { FixturesHeader } from '../components/FixturesHeader'
import { FixturesMap } from '../components/FixturesMap'
import { FixturesViewToggle } from '../components/FixturesViewToggle'
import { useFixturesMapViewModel } from '../model/useFixturesMapViewModel'

export function FixturesMapScreen() {
  return (
    <LocationPermissionGate>{(position) => <FixturesMapContent devicePosition={position} />}</LocationPermissionGate>
  )
}

function FixturesMapContent({ devicePosition }: { devicePosition: Coordinates }) {
  const { t } = useTranslation()
  const theme = useAppTheme()
  const vm = useFixturesMapViewModel(devicePosition)
  const hasSelection = vm.selectedFixtures.length > 0

  return (
    <View style={styles.screen}>
      <FixturesHeader filtersState={vm.filtersState} onLocate={vm.recenter} />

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

          {(vm.isPending || vm.isFetching) && <ProgressBar indeterminate style={styles.progress} />}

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

          {vm.isError && (
            <View style={[styles.errorOverlay, { backgroundColor: theme.colors.background }]}>
              <ErrorState onRetry={vm.refetch} />
            </View>
          )}

          {/* The selection panel takes the bottom of the screen and has its own close action. */}
          {!hasSelection && <FixturesViewToggle view="map" onSwitch={vm.filtersState.switchView} />}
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
  errorOverlay: {
    ...StyleSheet.absoluteFill,
    opacity: 0.96,
  },
})
