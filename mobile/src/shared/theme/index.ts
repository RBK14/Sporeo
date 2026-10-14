import {
  DarkTheme as NavigationDarkTheme,
  DefaultTheme as NavigationLightTheme,
  type Theme as NavigationTheme,
} from 'expo-router'
import { MD3DarkTheme, MD3LightTheme, type MD3Theme, useTheme } from 'react-native-paper'

// Brand palette – kept in sync with web/src/shared/themes/index.ts (no shared package yet).
export const colors = {
  brand: {
    primary: '#2584FF',
    light: '#5CE1FF',
    dark: '#0D52CD',
  },
  common: {
    white: '#FFFFFF',
    black: '#000000',
  },
  neutral: {
    background: '#F4F7FA',
    border: '#E2E8F0',
    textPrimary: '#0F172A',
    textSecondary: '#475569',
    textDisabled: '#94A3B8',
    surfaceHover: '#F1F5F9',
  },
  // Near-black neutrals matching the dark brand background and the dark app icon.
  neutralDark: {
    background: '#0B0B0C',
    surface: '#161618',
    surfaceVariant: '#232326',
    border: '#3A3A3F',
    textPrimary: '#F1F5F9',
    textSecondary: '#94A3B8',
  },
  status: {
    success: '#10B981',
    warning: '#F59E0B',
    error: '#EF4444',
    info: '#0EA5E9',
  },
  // Tinted backgrounds and darker text tones for status chips and banners.
  statusSurface: {
    success: { light: '#D1FAE5', dark: '#047857' },
    warning: { light: '#FEF3C7', dark: '#B45309' },
    error: { light: '#FEE2E2', dark: '#B91C1C' },
    info: { light: '#E0F2FE', dark: '#0369A1' },
  },
} as const

export type StatusColorKey = keyof typeof colors.status

// App-specific tokens Paper has no slot for. Read them via useAppTheme().
const custom = {
  brand: colors.brand,
  status: colors.status,
  statusSurface: colors.statusSurface,
}

export type AppTheme = MD3Theme & { custom: typeof custom }

export const lightTheme: AppTheme = {
  ...MD3LightTheme,
  colors: {
    ...MD3LightTheme.colors,
    primary: colors.brand.primary,
    onPrimary: colors.common.white,
    primaryContainer: '#D6E7FF',
    onPrimaryContainer: colors.brand.dark,
    secondary: colors.brand.light,
    onSecondary: colors.neutral.textPrimary,
    secondaryContainer: '#DDF8FF',
    onSecondaryContainer: colors.neutral.textPrimary,
    background: colors.neutral.background,
    onBackground: colors.neutral.textPrimary,
    surface: colors.common.white,
    onSurface: colors.neutral.textPrimary,
    surfaceVariant: colors.neutral.surfaceHover,
    onSurfaceVariant: colors.neutral.textSecondary,
    outline: colors.neutral.textDisabled,
    outlineVariant: colors.neutral.border,
    error: colors.status.error,
    onError: colors.common.white,
    errorContainer: colors.statusSurface.error.light,
    onErrorContainer: colors.statusSurface.error.dark,
    inversePrimary: colors.brand.light,
  },
  custom,
}

export const darkTheme: AppTheme = {
  ...MD3DarkTheme,
  colors: {
    ...MD3DarkTheme.colors,
    primary: colors.brand.primary,
    onPrimary: colors.common.white,
    primaryContainer: colors.brand.dark,
    onPrimaryContainer: '#D6E7FF',
    secondary: colors.brand.light,
    onSecondary: colors.common.black,
    secondaryContainer: '#0E4A5C',
    onSecondaryContainer: '#DDF8FF',
    background: colors.neutralDark.background,
    onBackground: colors.neutralDark.textPrimary,
    surface: colors.neutralDark.surface,
    onSurface: colors.neutralDark.textPrimary,
    surfaceVariant: colors.neutralDark.surfaceVariant,
    onSurfaceVariant: colors.neutralDark.textSecondary,
    outline: colors.neutralDark.textSecondary,
    outlineVariant: colors.neutralDark.border,
    error: colors.status.error,
    onError: colors.common.white,
    errorContainer: colors.statusSurface.error.dark,
    onErrorContainer: colors.statusSurface.error.light,
    inversePrimary: colors.brand.dark,
  },
  custom,
}

export const useAppTheme = () => useTheme<AppTheme>()

// React Navigation (headers, tab bar, screen backgrounds) uses the same colours as Paper.
const toNavigationTheme = (theme: AppTheme, base: NavigationTheme): NavigationTheme => ({
  ...base,
  colors: {
    ...base.colors,
    primary: theme.colors.primary,
    background: theme.colors.background,
    card: theme.colors.surface,
    text: theme.colors.onSurface,
    border: theme.colors.outlineVariant,
    notification: theme.colors.error,
  },
})

export const navigationLightTheme = toNavigationTheme(lightTheme, NavigationLightTheme)
export const navigationDarkTheme = toNavigationTheme(darkTheme, NavigationDarkTheme)
