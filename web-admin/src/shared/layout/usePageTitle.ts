// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useEffect } from 'react'
import { useLocation } from '@tanstack/react-router'

import { useLayoutStore } from './layoutStore'

// Replaces the route's static title in the TopBar with a title from loaded data (e.g. the name of a fixture).
// Until the title is known, the route's staticData title is shown.
export const usePageTitle = (title?: string) => {
  const setPageTitle = useLayoutStore((state) => state.setPageTitle)
  const pathname = useLocation({ select: (location) => location.pathname })

  useEffect(() => {
    setPageTitle(title === undefined ? undefined : { pathname, text: title })
    // Cleared on unmount, so the next page does not inherit it.
    return () => setPageTitle(undefined)
  }, [title, pathname, setPageTitle])
}
