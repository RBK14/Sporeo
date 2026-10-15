import {
  Camera,
  type CameraRef,
  GeoJSONSource,
  type GeoJSONSourceRef,
  Images,
  type InitialViewState,
  Layer,
  type LngLat,
  Map,
  type MapRef,
  NativeUserLocation,
  type PixelPoint,
  type ViewStateChangeEvent,
} from '@maplibre/maplibre-react-native'
import { type RefObject } from 'react'
import { StyleSheet, View } from 'react-native'

import { useMapStyle } from '@/shared/map/useMapStyle'
import { useAppTheme } from '@/shared/theme'

import { CLUSTER_LAYER_ID, FIXTURE_SOURCE_ID, POINT_LAYER_ID } from '../model/useFixturesMapViewModel'
import { useSportMarkerImages } from '../model/useSportMarkerImages'

// The OpenFreeMap glyph set has no bold face.
const LABEL_FONT = ['Noto Sans Regular']

interface FixturesMapProps {
  featureCollection: GeoJSON.FeatureCollection
  selectedIds: string[]
  initialViewState: InitialViewState
  mapRef: RefObject<MapRef | null>
  sourceRef: RefObject<GeoJSONSourceRef | null>
  cameraRef: RefObject<CameraRef | null>
  onPress: (point: PixelPoint, lngLat: LngLat) => void
  onRegionDidChange: (event: ViewStateChangeEvent) => void
}

// Fixtures on an OpenFreeMap map, clustered natively with the number of events per cluster.
export function FixturesMap({
  featureCollection,
  selectedIds,
  initialViewState,
  mapRef,
  sourceRef,
  cameraRef,
  onPress,
  onRegionDidChange,
}: FixturesMapProps) {
  const theme = useAppTheme()
  const mapStyle = useMapStyle()
  const markerImages = useSportMarkerImages()
  const markerBorder = theme.colors.surface

  if (!mapStyle) {
    return <View style={[styles.map, { backgroundColor: theme.custom.map.background }]} />
  }

  return (
    <Map
      ref={mapRef}
      style={styles.map}
      mapStyle={mapStyle}
      onPress={(event) => onPress(event.nativeEvent.point, event.nativeEvent.lngLat)}
      onRegionDidChange={(event) => onRegionDidChange(event.nativeEvent)}
      compass={false}
      logo={false}
      attributionPosition={{ bottom: 8, left: 8 }}
      touchPitch={false}
    >
      <Camera ref={cameraRef} initialViewState={initialViewState} minZoom={4} maxZoom={18} />
      {/* Explicit, as Android otherwise keeps the compass render mode with its heading arrow. */}
      <NativeUserLocation mode="default" />
      {markerImages && <Images images={markerImages} />}

      <GeoJSONSource ref={sourceRef} id={FIXTURE_SOURCE_ID} data={featureCollection} cluster clusterRadius={48}>
        <Layer
          id={CLUSTER_LAYER_ID}
          type="circle"
          filter={['has', 'point_count']}
          paint={{
            'circle-color': theme.colors.primary,
            // Grows with the number of fixtures in the cluster.
            'circle-radius': ['step', ['get', 'point_count'], 22, 10, 26, 50, 32],
            'circle-stroke-width': 3,
            'circle-stroke-color': markerBorder,
          }}
        />
        <Layer
          id={`${CLUSTER_LAYER_ID}-count`}
          type="symbol"
          filter={['has', 'point_count']}
          layout={{
            'text-field': ['get', 'point_count_abbreviated'],
            'text-font': LABEL_FONT,
            'text-size': 16,
            'text-allow-overlap': true,
          }}
          paint={{ 'text-color': theme.colors.onPrimary }}
        />
        <Layer
          id={POINT_LAYER_ID}
          type="circle"
          filter={['!', ['has', 'point_count']]}
          paint={{
            'circle-color': [
              'case',
              ['in', ['get', 'id'], ['literal', selectedIds]],
              theme.custom.brand.dark,
              theme.colors.primary,
            ],
            'circle-radius': ['case', ['in', ['get', 'id'], ['literal', selectedIds]], 19, 16],
            'circle-stroke-width': 3,
            'circle-stroke-color': markerBorder,
          }}
        />
        {markerImages && (
          <Layer
            id={`${POINT_LAYER_ID}-icon`}
            type="symbol"
            filter={['!', ['has', 'point_count']]}
            layout={{
              'icon-image': ['get', 'icon'],
              // The glyphs are rendered at device resolution but drawn as 1x – scaled to ~18dp.
              'icon-size': 0.55,
              'icon-allow-overlap': true,
              'icon-ignore-placement': true,
            }}
          />
        )}
      </GeoJSONSource>
    </Map>
  )
}

const styles = StyleSheet.create({
  map: {
    flex: 1,
  },
})
