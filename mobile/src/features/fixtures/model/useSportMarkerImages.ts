// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { MaterialCommunityIcons } from '@expo/vector-icons'
import { useEffect, useState } from 'react'

import { SPORT_ICON_NAMES } from './sportIcon'

type IconName = keyof typeof MaterialCommunityIcons.glyphMap
// Icon name → rendered image URI.
export type SportMarkerImages = Record<string, string>

const ICON_SIZE = 18
const ICON_COLOR = '#ffffff'

// Sport icons rendered once to images, so map symbol layers can draw them by name.
export function useSportMarkerImages() {
  const [images, setImages] = useState<SportMarkerImages | null>(null)

  useEffect(() => {
    let isMounted = true

    void Promise.all(
      SPORT_ICON_NAMES.map(async (name) => {
        const source = await MaterialCommunityIcons.getImageSource(name as IconName, ICON_SIZE, ICON_COLOR)
        return [name, source] as const
      }),
    ).then((entries) => {
      if (isMounted) {
        setImages(
          Object.fromEntries(entries.flatMap(([name, source]) => (source?.uri ? [[name, source.uri]] : []))),
        )
      }
    })

    return () => {
      isMounted = false
    }
  }, [])

  return images
}
