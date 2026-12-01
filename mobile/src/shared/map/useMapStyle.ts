// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type StyleSpecification } from '@maplibre/maplibre-react-native'
import { useQuery } from '@tanstack/react-query'
import { useMemo } from 'react'

import { useAppTheme } from '@/shared/theme'

import { applyMapPalette, MAP_BASE_STYLE_URLS, type MapScheme } from './mapStyle'

const fetchBaseStyle = async (scheme: MapScheme): Promise<StyleSpecification> => {
  const response = await fetch(MAP_BASE_STYLE_URLS[scheme])

  if (!response.ok) {
    throw new Error(`Map style request failed with ${response.status}.`)
  }

  return (await response.json()) as StyleSpecification
}

// The OpenFreeMap style recoloured with the current theme's map palette.
// null while the base style loads (render nothing rather than flash the unthemed map);
// the plain style URL if it cannot be fetched, so the map still works.
export function useMapStyle(): StyleSpecification | string | null {
  const theme = useAppTheme()
  const scheme: MapScheme = theme.dark ? 'dark' : 'light'

  const { data, isError } = useQuery({
    queryKey: ['map-style', scheme],
    queryFn: () => fetchBaseStyle(scheme),
    // Fetched once per session.
    staleTime: Infinity,
    gcTime: Infinity,
    // No retries – a failed fetch falls back to the plain style URL at once instead of a blank map for seconds.
    retry: false,
  })

  return useMemo(() => {
    if (data) {
      return applyMapPalette(data, theme.custom.map)
    }

    return isError ? MAP_BASE_STYLE_URLS[scheme] : null
  }, [data, isError, scheme, theme.custom.map])
}
