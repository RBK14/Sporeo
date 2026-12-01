// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

// Hides content visually but keeps it for screen readers (e.g. the header of an icon-only column).
// Sizes are px strings on purpose: in `sx`, plain numbers are theme values (width: 1 means 100%, margin: -1 means
// one spacing unit), which would stretch the element and widen its scroll container.
export const visuallyHidden = {
  position: 'absolute',
  width: '1px',
  height: '1px',
  margin: '-1px',
  padding: 0,
  border: 0,
  overflow: 'hidden',
  clip: 'rect(0 0 0 0)',
  whiteSpace: 'nowrap',
} as const
