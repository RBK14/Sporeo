import { useEffect } from 'react'

import { useLayoutStore } from './layoutStore'

// Shows the subtitle under the page title in the TopBar. The title comes from the route's staticData,
// while the subtitle is set by the page itself because it may depend on loaded data.
export const usePageSubtitle = (subtitle?: string) => {
  const setPageSubtitle = useLayoutStore((state) => state.setPageSubtitle)

  useEffect(() => {
    setPageSubtitle(subtitle)
    // Cleared on unmount, so the next page does not inherit it.
    return () => setPageSubtitle(undefined)
  }, [subtitle, setPageSubtitle])
}
