// Brand theme – a copy of web-admin/src/shared/themes/index.ts, kept in sync by hand (no shared package yet).

import { createElement } from 'react'
import { alpha, createTheme } from '@mui/material/styles'
import CheckCircleOutlineRoundedIcon from '@mui/icons-material/CheckCircleOutlineRounded'
import ErrorOutlineRoundedIcon from '@mui/icons-material/ErrorOutlineRounded'
import InfoOutlinedIcon from '@mui/icons-material/InfoOutlined'
import WarningAmberRoundedIcon from '@mui/icons-material/WarningAmberRounded'

export const colors = {
  brand: {
    primary: '#2584FF',
    light: '#5CE1FF',
    dark: '#0D52CD',
  },
  common: {
    white: '#FFFFFF',
  },
  neutral: {
    background: '#F4F7FA',
    border: '#E2E8F0',
    textPrimary: '#0F172A',
    textSecondary: '#475569',
    // Extensions in the same cool slate family as the base neutrals.
    textDisabled: '#94A3B8',
    surfaceHover: '#F1F5F9',
  },
  status: {
    success: '#10B981',
    warning: '#F59E0B',
    error: '#EF4444',
    // Info is not in the base palette – a sky blue that sits between Brand Primary and Brand Light.
    info: '#0EA5E9',
  },
  // Tinted backgrounds and darker text tones for status chips and alerts (e.g. FixtureStatus, GeocodingStatus).
  statusSurface: {
    success: { light: '#D1FAE5', dark: '#047857' },
    warning: { light: '#FEF3C7', dark: '#B45309' },
    error: { light: '#FEE2E2', dark: '#B91C1C' },
    info: { light: '#E0F2FE', dark: '#0369A1' },
  },
  // Dark slate surface for the side navigation – sits between Text Primary and Text Secondary in the neutral family.
  navigation: {
    background: '#1E293B',
  },
} as const

// Palette entries with light / main / dark tones that components may receive as a `color` prop.
export type PaletteColorKey = 'primary' | 'secondary' | 'success' | 'warning' | 'error' | 'info'

// Palette entries backed by `colors.status` / `colors.statusSurface` – used for status chips and alerts.
export type StatusColorKey = keyof typeof colors.status

export const brandGradient =`linear-gradient(135deg, ${colors.brand.dark} 0%, ${colors.brand.primary} 50%, ${colors.brand.light} 100%)`

declare module '@mui/material/styles' {
  interface Palette {
    brand: {
      light: string
      main: string
      dark: string
      gradient: string
    }
    navigation: {
      background: string
    }
  }

  interface PaletteOptions {
    brand?: Partial<Palette['brand']>
    navigation?: Partial<Palette['navigation']>
  }
}

export const theme = createTheme({
  palette: {
    mode: 'light',
    primary: {
      light: colors.brand.light,
      main: colors.brand.primary,
      dark: colors.brand.dark,
      contrastText: colors.common.white,
    },
    secondary: {
      light: alpha(colors.brand.light, 0.15),
      main: colors.brand.light,
      dark: colors.brand.primary,
      contrastText: colors.neutral.textPrimary,
    },
    brand: {
      light: colors.brand.light,
      main: colors.brand.primary,
      dark: colors.brand.dark,
      gradient: brandGradient,
    },
    navigation: {
      background: colors.navigation.background,
    },
    success: {
      light: colors.statusSurface.success.light,
      main: colors.status.success,
      dark: colors.statusSurface.success.dark,
      contrastText: colors.common.white,
    },
    warning: {
      light: colors.statusSurface.warning.light,
      main: colors.status.warning,
      dark: colors.statusSurface.warning.dark,
      contrastText: colors.neutral.textPrimary,
    },
    error: {
      light: colors.statusSurface.error.light,
      main: colors.status.error,
      dark: colors.statusSurface.error.dark,
      contrastText: colors.common.white,
    },
    info: {
      light: colors.statusSurface.info.light,
      main: colors.status.info,
      dark: colors.statusSurface.info.dark,
      contrastText: colors.common.white,
    },
    background: {
      default: colors.neutral.background,
      paper: colors.common.white,
    },
    text: {
      primary: colors.neutral.textPrimary,
      secondary: colors.neutral.textSecondary,
      disabled: colors.neutral.textDisabled,
    },
    divider: colors.neutral.border,
    action: {
      hover: alpha(colors.brand.light, 0.1),
      selected: alpha(colors.brand.light, 0.15),
      focus: alpha(colors.brand.primary, 0.12),
    },
  },
  components: {
    // One look for every alert (FormAlert, ErrorState, the snackbar): a 20px icon on the first line of the message,
    // however many lines it wraps to, and a message that keeps the whole width.
    MuiAlert: {
      defaultProps: {
        iconMapping: {
          success: createElement(CheckCircleOutlineRoundedIcon, { fontSize: 'inherit' }),
          info: createElement(InfoOutlinedIcon, { fontSize: 'inherit' }),
          warning: createElement(WarningAmberRoundedIcon, { fontSize: 'inherit' }),
          error: createElement(ErrorOutlineRoundedIcon, { fontSize: 'inherit' }),
        },
      },
      styleOverrides: {
        root: { alignItems: 'flex-start', borderRadius: 8 },
        // The line height of the message (body2) is 20px, so a 20px icon with the same padding sits on its first line.
        icon: { fontSize: 20, padding: '8px 0', marginRight: 10 },
        message: { padding: '8px 0', minWidth: 0, overflowWrap: 'anywhere' },
        action: { paddingTop: 2 },
      },
    },
  },
})
