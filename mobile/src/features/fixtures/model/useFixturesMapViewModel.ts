import {
  type CameraRef,
  type GeoJSONSourceRef,
  type LngLat,
  type MapRef,
  type PixelPoint,
  type ViewStateChangeEvent,
} from '@maplibre/maplibre-react-native'
import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { LayoutAnimation, useWindowDimensions } from 'react-native'

import { type Coordinates } from '@/shared/hooks/useDeviceLocation'
import { distanceKm, zoomForRadius } from '@/shared/utils/geo'

import { type NearbyFixture } from './nearbyFixture'
import { sportIcon } from './sportIcon'
import { toNearbyFixturesParams } from './toNearbyFixturesParams'
import { useFixtureFilters } from './useFixtureFilters'
import { useNearbyFixtures } from './useNearbyFixtures'

export const FIXTURE_SOURCE_ID = 'fixtures'
export const CLUSTER_LAYER_ID = 'fixture-clusters'
export const POINT_LAYER_ID = 'fixture-points'

// "Search this area" appears once the map centre moved this share of the radius away from the origin.
const AREA_SHIFT_RATIO = 0.25

const EMPTY_FIXTURES: NearbyFixture[] = []

const toLngLat = ({ latitude, longitude }: Coordinates): LngLat => [longitude, latitude]

// The selection panel pushes the map up – animate the resize instead of jumping.
const animateLayout = () => LayoutAnimation.configureNext(LayoutAnimation.Presets.easeInEaseOut)

interface FixtureProperties {
  id?: string
  // Name of the pre-rendered sport marker image.
  icon?: string
  cluster?: boolean
  cluster_id?: number
  point_count?: number
}

// Owns the map screen: filters, the search origin, the fixtures within the radius,
// the GeoJSON fed to the clustered source, the selection shown under the map and the camera.
export function useFixturesMapViewModel(devicePosition: Coordinates) {
  const filtersState = useFixtureFilters()
  const { filters, origin: areaOrigin, setOrigin } = filtersState
  const origin = areaOrigin ?? devicePosition
  const { width } = useWindowDimensions()

  const query = useNearbyFixtures(toNearbyFixturesParams(filters, origin))
  const fixtures = query.data?.fixtures ?? EMPTY_FIXTURES

  const featureCollection = useMemo<GeoJSON.FeatureCollection<GeoJSON.Point, FixtureProperties>>(
    () => ({
      type: 'FeatureCollection',
      features: fixtures.map((fixture) => ({
        type: 'Feature',
        id: fixture.id,
        geometry: { type: 'Point', coordinates: [fixture.longitude, fixture.latitude] },
        properties: { id: fixture.id, icon: sportIcon(fixture.sportName) },
      })),
    }),
    [fixtures],
  )

  // --- Selection: a tapped point or every fixture of a tapped cluster ---
  const mapRef = useRef<MapRef>(null)
  const sourceRef = useRef<GeoJSONSourceRef>(null)
  const cameraRef = useRef<CameraRef>(null)
  const [selectedIds, setSelectedIds] = useState<string[]>([])

  // Derived from the current results, so a refetch with other filters drops stale selections.
  const selectedFixtures = useMemo(() => {
    const ids = new Set(selectedIds)
    return fixtures.filter((fixture) => ids.has(fixture.id))
  }, [fixtures, selectedIds])

  // Forget selected fixtures that left the results – otherwise they would pop back up
  // when the filters change back. Adjusted while rendering, when the results change.
  const [selectionResults, setSelectionResults] = useState(fixtures)
  if (selectionResults !== fixtures) {
    setSelectionResults(fixtures)
    const present = new Set(fixtures.map((fixture) => fixture.id))

    if (!selectedIds.every((id) => present.has(id))) {
      setSelectedIds(selectedIds.filter((id) => present.has(id)))
    }
  }

  const pressMap = useCallback(async (point: PixelPoint, lngLat: LngLat) => {
    // The panel under the map shrinks it – centre on the selection so it stays in view.
    const focus = (feature: GeoJSON.Feature | undefined) => {
      const center = feature?.geometry.type === 'Point' ? (feature.geometry.coordinates as LngLat) : lngLat
      cameraRef.current?.easeTo({ center, duration: 300 })
    }

    try {
      const features =
        (await mapRef.current?.queryRenderedFeatures(point, { layers: [CLUSTER_LAYER_ID, POINT_LAYER_ID] })) ?? []
      const cluster = features.find((feature) => (feature.properties as FixtureProperties | null)?.cluster)
      const clusterProps = cluster?.properties as FixtureProperties | undefined

      if (clusterProps?.cluster_id !== undefined && clusterProps.point_count !== undefined) {
        const leaves =
          (await sourceRef.current?.getClusterLeaves(clusterProps.cluster_id, clusterProps.point_count, 0)) ?? []
        animateLayout()
        setSelectedIds(leaves.map((leaf) => String((leaf.properties as FixtureProperties | null)?.id)))
        focus(cluster)
        return
      }

      // Several fixtures at one venue overlap exactly – select all of them.
      const ids = features
        .map((feature) => (feature.properties as FixtureProperties | null)?.id)
        .filter((id): id is string => typeof id === 'string')
      animateLayout()
      setSelectedIds([...new Set(ids)])

      if (ids.length > 0) {
        focus(features[0])
      }
    } catch {
      // The tapped cluster was rebuilt by new data in the meantime – keep the current selection, the next tap works.
    }
  }, [])

  const clearSelection = useCallback(() => {
    animateLayout()
    setSelectedIds([])
  }, [])

  // --- Camera and "search this area" ---
  const [mapCenter, setMapCenter] = useState<Coordinates | null>(null)
  const zoom = zoomForRadius(filters.radiusKm, origin.latitude, width)

  // Read once by the camera on mount.
  const [initialViewState] = useState(() => ({ center: toLngLat(origin), zoom }))

  const changeRegion = useCallback((event: ViewStateChangeEvent) => {
    if (event.userInteraction) {
      setMapCenter({ latitude: event.center[1], longitude: event.center[0] })
    }
  }, [])

  // Fit the search circle when the radius changes.
  const previousRadius = useRef(filters.radiusKm)
  useEffect(() => {
    if (previousRadius.current !== filters.radiusKm) {
      previousRadius.current = filters.radiusKm
      cameraRef.current?.easeTo({ center: toLngLat(origin), zoom, duration: 400 })
    }
  }, [filters.radiusKm, origin, zoom])

  const isAreaChanged = mapCenter !== null && distanceKm(mapCenter, origin) > filters.radiusKm * AREA_SHIFT_RATIO

  const searchThisArea = () => {
    if (mapCenter) {
      setOrigin(mapCenter)
      setMapCenter(null)
      clearSelection()
    }
  }

  const recenter = () => {
    setOrigin(null)
    setMapCenter(null)
    cameraRef.current?.flyTo({
      center: toLngLat(devicePosition),
      zoom: zoomForRadius(filters.radiusKm, devicePosition.latitude, width),
      // Back to north-up as well – the user may have rotated the map.
      bearing: 0,
      duration: 600,
    })
  }

  return {
    filtersState,
    isPending: query.isPending,
    isFetching: query.isFetching,
    // A failed refetch keeps the loaded markers – the error only covers a map with nothing to show.
    isError: query.isError && !query.data,
    refetch: () => void query.refetch(),
    featureCollection,
    mapRef,
    sourceRef,
    cameraRef,
    initialViewState,
    pressMap,
    changeRegion,
    selectedIds,
    selectedFixtures,
    clearSelection,
    isAreaChanged,
    searchThisArea,
    recenter,
  }
}
