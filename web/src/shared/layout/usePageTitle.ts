import { useEffect } from 'react'

import { useLayoutStore } from './layoutStore'

// Replaces the route's static title in the TopBar with a title from loaded data (e.g. the name of a fixture).
// Until the title is known, the route's staticData title is shown.
export const usePageTitle = (title?: string) => {
  const setPageTitle = useLayoutStore((state) => state.setPageTitle)

  useEffect(() => {
    setPageTitle(title)
    // Cleared on unmount, so the next page does not inherit it.
    return () => setPageTitle(undefined)
  }, [title, setPageTitle])
}
