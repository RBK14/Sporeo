// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type ReactNode } from 'react'
import { StyleSheet, View } from 'react-native'
import { IconButton, Text } from 'react-native-paper'
import { useSafeAreaInsets } from 'react-native-safe-area-context'
import { useTranslation } from 'react-i18next'

import { useAppTheme } from '@/shared/theme'

import { HeaderAccountActions } from './HeaderAccountActions'

interface ScreenHeaderProps {
  // A string renders the standard title; any other node (e.g. the brand) is rendered as is.
  title: ReactNode
  // Small line under a string title, e.g. the city of a venue.
  subtitle?: string
  // Screens pushed over the tabs get a back arrow instead of the account actions.
  onBack?: () => void
  // Extra rows under the title, e.g. search and filters.
  children?: ReactNode
}

// Shared app header; owns the top safe-area inset.
export function ScreenHeader({ title, subtitle, onBack, children }: ScreenHeaderProps) {
  const { t } = useTranslation()
  const theme = useAppTheme()
  const insets = useSafeAreaInsets()

  return (
    <View
      style={[
        styles.header,
        {
          paddingTop: insets.top + 8,
          paddingLeft: insets.left + 16,
          paddingRight: insets.right + 16,
          backgroundColor: theme.colors.background,
          borderBottomColor: theme.colors.outlineVariant,
        },
      ]}
    >
      <View style={[styles.row, { minHeight: theme.custom.size.headerControl }]}>
        {onBack && (
          <IconButton
            icon="arrow-left"
            onPress={onBack}
            accessibilityLabel={t('common.actions.back')}
            style={styles.back}
          />
        )}
        <View style={styles.title}>
          {typeof title === 'string' ? (
            <Text variant="titleLarge" numberOfLines={1} style={styles.titleText} accessibilityRole="header">
              {title}
            </Text>
          ) : (
            title
          )}
          {subtitle && (
            <Text variant="bodySmall" numberOfLines={1} style={{ color: theme.colors.onSurfaceVariant }}>
              {subtitle}
            </Text>
          )}
        </View>
        {!onBack && <HeaderAccountActions />}
      </View>
      {children}
    </View>
  )
}

const styles = StyleSheet.create({
  header: {
    gap: 10,
    paddingBottom: 12,
    borderBottomWidth: StyleSheet.hairlineWidth,
  },
  row: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 8,
  },
  // Pulls the arrow's touch padding into the gutter, so the icon lines up with the content.
  back: {
    margin: 0,
    marginLeft: -8,
  },
  title: {
    flex: 1,
  },
  titleText: {
    fontWeight: '800',
    // Android pads the text box above the glyphs, which pushes them off the buttons' centre.
    includeFontPadding: false,
  },
})
