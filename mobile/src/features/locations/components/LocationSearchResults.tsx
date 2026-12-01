// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useState } from 'react'
import { ScrollView, StyleSheet, View } from 'react-native'
import { ActivityIndicator, Button, Dialog, HelperText, IconButton, List, Portal, Text } from 'react-native-paper'
import { useTranslation } from 'react-i18next'

import { useAppTheme } from '@/shared/theme'

import { type LocationSearchState } from '../model/useLocationSearch'
import { hasFreshCoordinates } from '../stores/recentLocationsStore'

import { GoogleMapsAttribution } from './GoogleMapsAttribution'

interface LocationSearchResultsProps {
  search: LocationSearchState
}

// The full-screen panel under the search bar: recent locations before typing, then suggestions.
// It covers the screen content, so Places content is never shown next to the map.
export function LocationSearchResults({ search }: LocationSearchResultsProps) {
  const { t } = useTranslation()
  const theme = useAppTheme()
  const { status, selectionError, isResolving } = search
  const [isInfoOpen, setIsInfoOpen] = useState(false)

  const renderMessage = (message: string) => (
    <Text variant="bodyMedium" style={[styles.message, { color: theme.colors.onSurfaceVariant }]}>
      {message}
    </Text>
  )

  const renderRecent = () => {
    if (!search.hasHydrated) {
      return <ActivityIndicator style={styles.loader} />
    }

    if (search.recent.length === 0) {
      return status === 'recent' ? renderMessage(t('fixtures.search.recentEmpty')) : null
    }

    return (
      <View>
        <Text variant="labelMedium" style={[styles.recentHeader, { color: theme.colors.onSurfaceVariant }]}>
          {t('fixtures.search.recent')}
        </Text>
        {search.recent.map((entry) => {
          // Stored coordinates expire after 30 days and need a request to refresh.
          const isUnavailable = !search.isOnline && !hasFreshCoordinates(entry)

          return (
            <List.Item
              key={entry.placeId}
              title={entry.label}
              titleStyle={[styles.title, styles.recentTitle]}
              description={isUnavailable ? t('fixtures.search.staleOffline') : undefined}
              descriptionStyle={styles.recentDescription}
              left={(props) => <List.Icon {...props} icon="history" />}
              // Removing is local only, so it works offline and for stale entries too.
              right={() => (
                <IconButton
                  icon="close"
                  size={18}
                  style={styles.removeButton}
                  onPress={() => search.removeRecent(entry.placeId)}
                  disabled={isResolving}
                  accessibilityLabel={t('fixtures.search.removeRecent', { label: entry.label })}
                />
              )}
              onPress={() => search.selectRecent(entry)}
              disabled={isUnavailable || isResolving}
              style={[styles.recentItem, isUnavailable && styles.disabled]}
            />
          )
        })}
      </View>
    )
  }

  const renderSuggestions = () => {
    switch (status) {
      case 'loading':
        return <ActivityIndicator style={styles.loader} />
      case 'empty':
        return renderMessage(t('fixtures.search.noResults'))
      case 'unavailable':
        return renderMessage(t('fixtures.search.unavailable'))
      case 'cooldown':
        return renderMessage(t('fixtures.search.tooManyRequests'))
      case 'tooShort':
        return renderMessage(t('fixtures.search.tooShort'))
      case 'results':
        return search.suggestions.map((suggestion) => (
          <List.Item
            key={suggestion.placeId}
            title={suggestion.mainText}
            titleStyle={styles.title}
            description={suggestion.secondaryText}
            left={(props) => <List.Icon {...props} icon="map-marker-outline" />}
            onPress={() => search.selectSuggestion(suggestion)}
            disabled={isResolving}
          />
        ))
      default:
        return null
    }
  }

  return (
    <View style={[styles.panel, { backgroundColor: theme.colors.background }]}>
      {isResolving && <ActivityIndicator style={styles.loader} />}

      {selectionError && (
        <HelperText type="error" visible>
          {t(`fixtures.search.errors.${selectionError}`)}
        </HelperText>
      )}

      {/* Taps go to the items without closing the keyboard first. */}
      <ScrollView keyboardShouldPersistTaps="handled" style={styles.list}>
        {status === 'offline' && renderMessage(t('fixtures.search.offline'))}
        {status === 'recent' || status === 'offline' ? renderRecent() : renderSuggestions()}
      </ScrollView>

      {/* Outside the scroll view, so the attribution is always visible and never covered by the list. */}
      <View style={[styles.footer, { borderTopColor: theme.colors.outlineVariant }]}>
        <GoogleMapsAttribution />
        <IconButton
          icon="information-outline"
          size={18}
          style={styles.infoButton}
          onPress={() => setIsInfoOpen(true)}
          accessibilityLabel={t('fixtures.search.rankingInfo.open')}
        />
      </View>

      <Portal>
        <Dialog visible={isInfoOpen} onDismiss={() => setIsInfoOpen(false)}>
          <Dialog.Title>{t('fixtures.search.rankingInfo.title')}</Dialog.Title>
          <Dialog.Content>
            <Text variant="bodyMedium">{t('fixtures.search.rankingInfo.body')}</Text>
          </Dialog.Content>
          <Dialog.Actions>
            <Button onPress={() => setIsInfoOpen(false)}>{t('fixtures.search.rankingInfo.close')}</Button>
          </Dialog.Actions>
        </Dialog>
      </Portal>
    </View>
  )
}

const styles = StyleSheet.create({
  // Fills the area under the search row and hides what is below it.
  panel: {
    position: 'absolute',
    top: 0,
    left: 0,
    right: 0,
    bottom: 0,
    zIndex: 10,
    elevation: 10,
  },
  list: {
    flex: 1,
  },
  footer: {
    flexDirection: 'row',
    alignItems: 'center',
    gap: 4,
    paddingLeft: 16,
    paddingRight: 8,
    borderTopWidth: StyleSheet.hairlineWidth,
  },
  infoButton: {
    margin: 0,
  },
  recentHeader: {
    paddingHorizontal: 16,
    paddingTop: 10,
    paddingBottom: 2,
  },
  recentItem: {
    paddingVertical: 2,
    paddingRight: 4,
  },
  title: {
    fontWeight: '600',
  },
  recentTitle: {
    fontSize: 14,
  },
  recentDescription: {
    fontSize: 12,
  },
  removeButton: {
    margin: 0,
    alignSelf: 'center',
  },
  message: {
    padding: 16,
  },
  loader: {
    padding: 16,
  },
  disabled: {
    opacity: 0.5,
  },
})
