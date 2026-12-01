// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { Camera, GeoJSONSource, Layer, Map } from '@maplibre/maplibre-react-native'
import { useMemo } from 'react'
import { type StyleProp, StyleSheet, View, type ViewStyle } from 'react-native'
import { useTranslation } from 'react-i18next'

import { type Coordinates } from '@/shared/hooks/useDeviceLocation'
import { useMapStyle } from '@/shared/map/useMapStyle'
import { useAppTheme } from '@/shared/theme'

const VENUE_ZOOM = 15

interface VenueMapProps {
  coordinates: Coordinates
  onPress: () => void
  style?: StyleProp<ViewStyle>
}

// A static preview of where the venue is: no gestures, one marker, a tap opens the maps app.
export function VenueMap({ coordinates, onPress, style }: VenueMapProps) {
  const { t } = useTranslation()
  const theme = useAppTheme()
  const mapStyle = useMapStyle()
  const { latitude, longitude } = coordinates

  const venuePoint = useMemo<GeoJSON.Feature<GeoJSON.Point>>(
    () => ({ type: 'Feature', geometry: { type: 'Point', coordinates: [longitude, latitude] }, properties: {} }),
    [latitude, longitude],
  )

  return (
    <View
      style={[
        styles.container,
        { borderRadius: theme.custom.radius.card, borderColor: theme.colors.outlineVariant },
        style,
      ]}
      accessible
      accessibilityRole="button"
      accessibilityLabel={t('venues.map')}
      // Screen readers activate the whole preview, not the native map underneath.
      onAccessibilityTap={onPress}
    >
      {mapStyle ? (
        <Map
          style={styles.map}
          mapStyle={mapStyle}
          onPress={onPress}
          dragPan={false}
          touchZoom={false}
          doubleTapZoom={false}
          doubleTapHoldZoom={false}
          touchRotate={false}
          touchPitch={false}
          compass={false}
          logo={false}
          attributionPosition={{ bottom: 8, left: 8 }}
        >
          {/* Keyed by the position – the camera only reads its initial view on mount. */}
          <Camera
            key={`${latitude},${longitude}`}
            initialViewState={{ center: [longitude, latitude], zoom: VENUE_ZOOM }}
          />
          <GeoJSONSource id="venue" data={venuePoint}>
            <Layer
              id="venue-point"
              type="circle"
              paint={{
                'circle-color': theme.colors.primary,
                'circle-radius': 12,
                'circle-stroke-width': 4,
                'circle-stroke-color': theme.colors.surface,
              }}
            />
          </GeoJSONSource>
        </Map>
      ) : (
        <View style={[styles.map, { backgroundColor: theme.custom.map.background }]} />
      )}
    </View>
  )
}

const styles = StyleSheet.create({
  container: {
    height: 170,
    overflow: 'hidden',
    borderWidth: StyleSheet.hairlineWidth,
  },
  map: {
    flex: 1,
  },
})
