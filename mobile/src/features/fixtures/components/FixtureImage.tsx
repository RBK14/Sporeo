// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { Image, type ImageStyle, type StyleProp } from 'react-native'
import { useTranslation } from 'react-i18next'

import { ImagePlaceholder } from '@/shared/components/ImagePlaceholder'

import { sportIcon } from '../model/sportIcon'

interface FixtureImageProps {
  sportName: string
  // Not provided by the API yet – the slot shows a sport placeholder until it is.
  imageUrl?: string | null
  style?: StyleProp<ImageStyle>
}

export function FixtureImage({ sportName, imageUrl, style }: FixtureImageProps) {
  const { t } = useTranslation()

  if (imageUrl) {
    return <Image source={{ uri: imageUrl }} style={style} resizeMode="cover" accessibilityIgnoresInvertColors />
  }

  return <ImagePlaceholder icon={sportIcon(sportName)} accessibilityLabel={t('fixtures.card.imagePlaceholder')} style={style} />
}
