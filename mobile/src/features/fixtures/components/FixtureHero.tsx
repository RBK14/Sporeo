// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useSafeAreaInsets } from 'react-native-safe-area-context'

import { FixtureImage } from './FixtureImage'

const IMAGE_HEIGHT = 220

interface FixtureHeroProps {
  sportName: string
  // Not provided by the API yet – the slot shows the sport placeholder until it is.
  imageUrl?: string | null
}

// Full-bleed event photo under the status bar. The screen floats its back button over it.
export function FixtureHero({ sportName, imageUrl }: FixtureHeroProps) {
  const insets = useSafeAreaInsets()

  return <FixtureImage sportName={sportName} imageUrl={imageUrl} style={{ height: insets.top + IMAGE_HEIGHT }} />
}
