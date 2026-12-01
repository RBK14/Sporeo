// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useEffect, useState } from 'react'

// Follows `value` once it has not changed for `delayMs` – e.g. to query the API only after typing pauses.
export const useDebouncedValue = <T>(value: T, delayMs: number): T => {
  const [debounced, setDebounced] = useState(value)

  useEffect(() => {
    const timeout = window.setTimeout(() => setDebounced(value), delayMs)

    return () => window.clearTimeout(timeout)
  }, [value, delayMs])

  return debounced
}
