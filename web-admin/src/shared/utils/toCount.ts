// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

// The API serializes 64-bit counts as `number | string`.
export const toCount = (value: number | string): number => {
  const count = Number(value)

  return Number.isFinite(count) ? count : 0
}
