// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { notify } from '@/shared/feedback/feedbackStore'
import { type DirectionsTarget, openDirections } from '@/shared/utils/maps'

// The Navigate action of a screen: starts directions and tells in the snackbar when no app could open them.
export function useDirections() {
  const open = (target: DirectionsTarget) => {
    void openDirections(target).then((isOpened) => {
      if (!isOpened) {
        notify.info('common.errors.mapsUnavailable')
      }
    })
  }

  return { open }
}
