// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import {
  DarkTheme as NavigationDarkTheme,
  DefaultTheme as NavigationLightTheme,
  type Theme as NavigationTheme,
} from 'expo-router'
import { MD3DarkTheme, MD3LightTheme, type MD3Theme, useTheme } from 'react-native-paper'

// Brand palette – kept in sync with web-admin/src/shared/themes/index.ts (no shared package yet).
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

// Base-map colours applied on top of the OpenFreeMap style (see shared/map/mapStyle.ts).
export interface MapPalette {
  background: string
  water: string
  park: string
  land: string
  roadMinor: string
  roadMajor: string
  roadCasing: string
  boundary: string
  label: string
  waterLabel: string
  labelHalo: string
}

const mapPalettes: Record<'light' | 'dark', MapPalette> = {
  light: {
    background: colors.neutral.background,
    water: '#D6E7FF',
    park: '#E4EFE9',
    land: '#EBEFF4',
    roadMinor: colors.neutral.border,
    roadMajor: colors.common.white,
    roadCasing: '#CBD5E1',
    boundary: colors.neutral.textDisabled,
    label: colors.neutral.textSecondary,
    waterLabel: colors.brand.dark,
    labelHalo: colors.common.white,
  },
  dark: {
    background: colors.neutralDark.background,
    water: '#0E2A4A',
    park: '#13201A',
    land: colors.neutralDark.surface,
    roadMinor: colors.neutralDark.surfaceVariant,
    roadMajor: colors.neutralDark.border,
    roadCasing: colors.neutralDark.surfaceVariant,
    boundary: colors.neutralDark.border,
    label: colors.neutralDark.textSecondary,
    waterLabel: colors.brand.light,
    labelHalo: colors.neutralDark.background,
  },
}

// App-specific tokens Paper has no slot for. Read them via useAppTheme().
const sharedCustom = {
  brand: colors.brand,
  status: colors.status,
  statusSurface: colors.statusSurface,
  // Corner radii from the mobile design (cards, inner blocks, chips and pills).
  radius: {
    card: 18,
    block: 14,
    chip: 8,
    pill: 999,
  },
  size: {
    // Height of the logo, title row and account buttons in the app header.
    headerControl: 44,
    // Height of the bottom tab bar above the safe area; the tabs layout sets it and the snackbar sits above it.
    tabBar: 49,
  },
}

type CustomTokens = typeof sharedCustom & { map: MapPalette }

export type AppTheme = MD3Theme & { custom: CustomTokens }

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
  custom: { ...sharedCustom, map: mapPalettes.light },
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
  custom: { ...sharedCustom, map: mapPalettes.dark },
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
