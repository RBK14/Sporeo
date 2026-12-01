// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type LayerSpecification, type StyleSpecification } from '@maplibre/maplibre-react-native'

import { type MapPalette } from '@/shared/theme'

// OpenFreeMap base styles – muted designs that take the brand palette well. No API key needed.
export const MAP_BASE_STYLE_URLS = {
  light: 'https://tiles.openfreemap.org/styles/positron',
  dark: 'https://tiles.openfreemap.org/styles/dark',
} as const

export type MapScheme = keyof typeof MAP_BASE_STYLE_URLS

type PaletteKey = keyof MapPalette

// Layer ids differ between OpenFreeMap styles (e.g. label_city vs place_city), so layers are
// matched by id pattern. The first matching rule wins; unmatched layers keep the base style.
const HIDDEN_LAYERS = /shield|oneway|dashline/
const COLOR_RULES: [pattern: RegExp, color: PaletteKey][] = [
  [/^water$|^waterway$/, 'water'],
  [/park|wood/, 'park'],
  [/residential|building/, 'land'],
  [/casing/, 'roadCasing'],
  [/_inner$/, 'roadMajor'],
  [/highway_minor|highway_path|_subtle$/, 'roadMinor'],
  [/^boundary/, 'boundary'],
]

const colorFor = (layerId: string): PaletteKey | undefined =>
  COLOR_RULES.find(([pattern]) => pattern.test(layerId))?.[1]

function themeLayer(layer: LayerSpecification, palette: MapPalette): LayerSpecification {
  if (HIDDEN_LAYERS.test(layer.id)) {
    return { ...layer, layout: { ...layer.layout, visibility: 'none' } }
  }

  switch (layer.type) {
    case 'background':
      return { ...layer, paint: { ...layer.paint, 'background-color': palette.background } }

    case 'symbol': {
      const textColor = /water/.test(layer.id) ? palette.waterLabel : palette.label
      return {
        ...layer,
        paint: { ...layer.paint, 'text-color': textColor, 'text-halo-color': palette.labelHalo },
      }
    }

    case 'fill':
    case 'line': {
      const key = colorFor(layer.id)

      if (!key) {
        return layer
      }

      const paintKey = layer.type === 'fill' ? 'fill-color' : 'line-color'
      return { ...layer, paint: { ...layer.paint, [paintKey]: palette[key] } } as LayerSpecification
    }

    default:
      return layer
  }
}

// Recolours an OpenFreeMap style with the app palette; tiles, glyphs and sprites stay as they are.
export const applyMapPalette = (style: StyleSpecification, palette: MapPalette): StyleSpecification => ({
  ...style,
  layers: style.layers.map((layer) => themeLayer(layer, palette)),
})
