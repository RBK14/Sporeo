// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useEffect, useState } from 'react'

const TICK_MS = 1000

// The seconds left until a rate-limited request may be sent again (Retry-After of a 429).
export const useRetryCountdown = () => {
  const [secondsLeft, setSecondsLeft] = useState(0)

  useEffect(() => {
    if (secondsLeft <= 0) {
      return
    }

    const timer = setTimeout(() => setSecondsLeft((seconds) => seconds - 1), TICK_MS)
    return () => clearTimeout(timer)
  }, [secondsLeft])

  return { secondsLeft, start: setSecondsLeft }
}
