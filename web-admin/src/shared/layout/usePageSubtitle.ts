// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useEffect } from 'react'
import { useLocation } from '@tanstack/react-router'

import { useLayoutStore } from './layoutStore'

// Shows the subtitle under the page title in the TopBar. The title comes from the route's staticData,
// while the subtitle is set by the page itself because it may depend on loaded data.
export const usePageSubtitle = (subtitle?: string) => {
  const setPageSubtitle = useLayoutStore((state) => state.setPageSubtitle)
  const pathname = useLocation({ select: (location) => location.pathname })

  useEffect(() => {
    setPageSubtitle(subtitle === undefined ? undefined : { pathname, text: subtitle })
    // Cleared on unmount, so the next page does not inherit it.
    return () => setPageSubtitle(undefined)
  }, [subtitle, pathname, setPageSubtitle])
}
