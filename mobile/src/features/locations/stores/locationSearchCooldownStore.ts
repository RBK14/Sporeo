// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { create } from 'zustand'

interface LocationSearchCooldownState {
  // Epoch ms until which no location request may be sent, or null.
  blockedUntil: number | null
  block: (durationMs: number) => void
  release: () => void
}

// After a 429 the Location API asks to wait (Retry-After). Shared by suggestions and details,
// kept in memory only – a restarted app starts without a cooldown.
export const useLocationSearchCooldownStore = create<LocationSearchCooldownState>()((set) => ({
  blockedUntil: null,
  block: (durationMs) =>
    set(({ blockedUntil }) => ({ blockedUntil: Math.max(blockedUntil ?? 0, Date.now() + durationMs) })),
  // A timeout of an earlier, shorter cooldown must not lift a longer one set in the meantime.
  release: () =>
    set(({ blockedUntil }) => (blockedUntil !== null && blockedUntil <= Date.now() ? { blockedUntil: null } : {})),
}))
