// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useEffect, useState } from 'react'

const TICK_MS = 1000

const secondsUntil = (retryAt: number | undefined, now: number): number =>
  retryAt === undefined ? 0 : Math.max(0, Math.ceil((retryAt - now) / 1000))

// The seconds left until a rate-limited request may be sent again: until `retryAt` of a 429 (epoch ms, see ApiError).
// Counted from the deadline, so a screen showing an older error waits only for what is left of it.
export const useRetryCountdown = (retryAt: number | undefined): number => {
  const [now, setNow] = useState(Date.now)
  const secondsLeft = secondsUntil(retryAt, now)

  useEffect(() => {
    if (secondsLeft <= 0) {
      return
    }

    const timer = setTimeout(() => setNow(Date.now()), TICK_MS)
    return () => clearTimeout(timer)
  }, [secondsLeft, now])

  return secondsLeft
}
