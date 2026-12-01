// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { Box } from '@mui/material'

import logo from '@/assets/brand/sporeo-logo-light-128.png'

interface AppLogoProps {
  size?: number
}

// Rendered from a 128px copy of the 1024px master – enough for 3× displays at the default size.
export const AppLogo = ({ size = 36 }: AppLogoProps) => (
  <Box
    component="img"
    src={logo}
    alt="Sporeo"
    sx={{ width: size, height: size, borderRadius: 1.5, flexShrink: 0, display: 'block' }}
  />
)
