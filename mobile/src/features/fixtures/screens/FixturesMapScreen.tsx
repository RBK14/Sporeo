// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { StyleSheet, View } from 'react-native'
import { ProgressBar } from 'react-native-paper'

import { ErrorState } from '@/shared/components/ErrorState'
import { LocationPermissionGate } from '@/shared/components/LocationPermissionGate'
import { OfflineBanner } from '@/shared/components/OfflineBanner'
import { type Coordinates } from '@/shared/hooks/useDeviceLocation'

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
  const vm = useFixturesMapViewModel(devicePosition)
  const hasSelection = vm.selectedFixtures.length > 0

  return (
    <FixturesHeader filtersState={vm.filtersState} onLocate={vm.recenter} onSelectPlace={vm.goToPlace}>
      <OfflineBanner hasData={vm.hasData} />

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
          />

          {/* Not for a request held back offline: the error card says why nothing loads. */}
          {(vm.isFetching || (!vm.hasData && !vm.loadError)) && <ProgressBar indeterminate style={styles.progress} />}

          {/* Over the dimmed map, which stays in place; the view toggle below stays reachable. */}
          {vm.loadError && (
            <ErrorState error={vm.loadError} onRetry={vm.retry} isRetrying={vm.isFetching} variant="card" />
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
    </FixturesHeader>
  )
}

const styles = StyleSheet.create({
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
})
