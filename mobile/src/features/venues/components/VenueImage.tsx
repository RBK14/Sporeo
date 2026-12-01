// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { Image, type ImageStyle, type StyleProp } from 'react-native'
import { useTranslation } from 'react-i18next'

import { ImagePlaceholder } from '@/shared/components/ImagePlaceholder'

interface VenueImageProps {
  // Not provided by the API yet – the slot shows a stadium placeholder until it is.
  imageUrl?: string | null
  style?: StyleProp<ImageStyle>
}

export function VenueImage({ imageUrl, style }: VenueImageProps) {
  const { t } = useTranslation()

  if (imageUrl) {
    return <Image source={{ uri: imageUrl }} style={style} resizeMode="cover" accessibilityIgnoresInvertColors />
  }

  return <ImagePlaceholder icon="stadium-variant" accessibilityLabel={t('venues.imagePlaceholder')} style={style} />
}
