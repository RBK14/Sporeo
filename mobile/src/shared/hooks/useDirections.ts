import { useState } from 'react'

import { type DirectionsTarget, openDirections } from '@/shared/utils/maps'

// The Navigate action of a screen: starts directions and remembers when no app could open them,
// so the screen can show MapsUnavailableSnackbar.
export function useDirections() {
  const [isUnavailable, setIsUnavailable] = useState(false)

  const open = (target: DirectionsTarget) => {
    void openDirections(target).then((isOpened) => setIsUnavailable(!isOpened))
  }

  return { open, isUnavailable, dismiss: () => setIsUnavailable(false) }
}
