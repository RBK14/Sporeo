import { ScrollView, StyleSheet, View } from 'react-native'
import { ActivityIndicator, HelperText, IconButton, List, Text } from 'react-native-paper'
import { useTranslation } from 'react-i18next'

import { useAppTheme } from '@/shared/theme'

import { type LocationSearchState } from '../model/useLocationSearch'
import { hasFreshCoordinates } from '../stores/recentLocationsStore'

interface LocationSearchResultsProps {
  search: LocationSearchState
}

const MAX_HEIGHT = 320

// The dropdown under the search bar: recent locations before typing, then suggestions.
export function LocationSearchResults({ search }: LocationSearchResultsProps) {
  const { t } = useTranslation()
  const theme = useAppTheme()
  const { status, selectionError, isResolving } = search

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
              description={isUnavailable ? t('fixtures.search.staleOffline') : entry.secondaryLabel}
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
    <View style={[styles.panel, { backgroundColor: theme.colors.surface, borderColor: theme.colors.outlineVariant }]}>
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
    </View>
  )
}

const styles = StyleSheet.create({
  panel: {
    borderWidth: 1,
    borderRadius: 12,
    overflow: 'hidden',
  },
  list: {
    maxHeight: MAX_HEIGHT,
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
