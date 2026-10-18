import * as Crypto from 'expo-crypto'
import { useNetworkState } from 'expo-network'
import { useCallback, useEffect, useState } from 'react'
import { BackHandler, Keyboard } from 'react-native'
import { useTranslation } from 'react-i18next'

import { type Coordinates } from '@/shared/hooks/useDeviceLocation'

import { getLocationDetails } from '../api/generated/locationsApi'
import { type LocationDetailsResponse, type LocationSuggestionResponse } from '../api/generated/models'
import { useLocationSearchCooldownStore } from '../stores/locationSearchCooldownStore'
import { hasFreshCoordinates, type RecentLocation, useRecentLocationsStore } from '../stores/recentLocationsStore'

import { classifyLocationError, getRetryAfterMs, type LocationSearchErrorKind } from './locationSearchErrors'
import { useLocationSearchSession } from './useLocationSearchSession'
import { useLocationSuggestions } from './useLocationSuggestions'

export interface SelectedPlace {
  coordinates: Coordinates
  label: string
}

// What the dropdown shows under the search bar.
export type LocationSearchStatus =
  | 'recent' // nothing typed – the recent locations
  | 'tooShort' // fewer than 3 characters – nothing is sent
  | 'loading'
  | 'results'
  | 'empty'
  | 'unavailable' // the provider or the backend failed – the history still works
  | 'cooldown' // 429 – waiting for Retry-After
  | 'offline' // searching is off, only the history is shown

// How many recent locations the dropdown shows.
const RECENT_VISIBLE_LIMIT = 5

// A failed pick, shown above the list.
export type LocationSelectionError = 'placeNotFound' | 'tooManyRequests' | 'unavailable'

const toSelectionError = (kind: LocationSearchErrorKind): LocationSelectionError => {
  switch (kind) {
    case 'invalid':
    case 'notFound':
      return 'placeNotFound'
    case 'tooManyRequests':
      return 'tooManyRequests'
    default:
      return 'unavailable'
  }
}

// The API may serialize the coordinates as numeric strings.
const toCoordinates = (details: LocationDetailsResponse): Coordinates => ({
  latitude: Number(details.latitude),
  longitude: Number(details.longitude),
})

interface UseLocationSearchOptions {
  onSelect: (place: SelectedPlace) => void
}

// Owns the location search of the fixtures header: the typed text, the search session,
// suggestions, the recent locations and resolving a pick into coordinates.
export function useLocationSearch({ onSelect }: UseLocationSearchOptions) {
  const { i18n } = useTranslation()
  const languageCode = i18n.language
  const [isOpen, setIsOpen] = useState(false)
  const [query, setQuery] = useState('')
  const [isResolving, setIsResolving] = useState(false)
  const [selectionError, setSelectionError] = useState<LocationSelectionError | null>(null)

  // Unknown (undefined) counts as online – requests fail on their own when it is not.
  const isOnline = useNetworkState().isConnected !== false

  const blockedUntil = useLocationSearchCooldownStore((state) => state.blockedUntil)
  const block = useLocationSearchCooldownStore((state) => state.block)
  const release = useLocationSearchCooldownStore((state) => state.release)
  const isCoolingDown = blockedUntil !== null

  // Lifts the cooldown once Retry-After has passed.
  useEffect(() => {
    if (blockedUntil === null) {
      return
    }

    const timeout = setTimeout(release, Math.max(0, blockedUntil - Date.now()))
    return () => clearTimeout(timeout)
  }, [blockedUntil, release])

  const recent = useRecentLocationsStore((state) => state.entries)
  const hasHydrated = useRecentLocationsStore((state) => state.hasHydrated)
  const { upsert, touch, remove } = useRecentLocationsStore.getState()

  const session = useLocationSearchSession()
  const { endSession } = session

  const suggestions = useLocationSuggestions({
    query,
    sessionToken: session.token,
    languageCode,
    canSearch: isOpen && isOnline && !isCoolingDown,
    ensureToken: session.ensureToken,
  })

  const open = () => {
    setIsOpen(true)
    setSelectionError(null)
  }

  // Closing without a pick abandons the session – the next search gets a new token.
  const close = useCallback(() => {
    Keyboard.dismiss()
    setIsOpen(false)
    setQuery('')
    setSelectionError(null)
    endSession()
  }, [endSession])

  // Android back closes the dropdown before leaving the screen.
  useEffect(() => {
    if (!isOpen) {
      return
    }

    const subscription = BackHandler.addEventListener('hardwareBackPress', () => {
      close()
      return true
    })

    return () => subscription.remove()
  }, [isOpen, close])

  const changeQuery = (text: string) => {
    setQuery(text)
    setSelectionError(null)
  }

  const finish = (place: SelectedPlace) => {
    close()
    onSelect(place)
  }

  const failSelection = (error: unknown): LocationSearchErrorKind => {
    const kind = classifyLocationError(error)

    if (kind === 'tooManyRequests') {
      block(getRetryAfterMs(error))
    }

    setSelectionError(toSelectionError(kind))
    return kind
  }

  // Ends the session whatever the result; on failure the dropdown stays open and
  // a retry runs in a new session (the list is refreshed with a new token).
  const selectSuggestion = async (suggestion: LocationSuggestionResponse) => {
    if (isResolving || isCoolingDown) {
      return
    }

    const sessionToken = session.tokenRef.current ?? Crypto.randomUUID()
    setIsResolving(true)
    setSelectionError(null)

    try {
      const details = await getLocationDetails(suggestion.placeId, {
        SessionToken: sessionToken,
        LanguageCode: languageCode,
      })
      const coordinates = toCoordinates(details)
      const now = new Date().toISOString()

      upsert({
        placeId: details.placeId,
        label: suggestion.mainText,
        secondaryLabel: suggestion.secondaryText ?? undefined,
        lat: coordinates.latitude,
        lng: coordinates.longitude,
        fetchedAt: now,
        lastUsedAt: now,
      })
      finish({ coordinates, label: suggestion.mainText })
    } catch (error) {
      failSelection(error)
    } finally {
      endSession()
      setIsResolving(false)
    }
  }

  // No session: coordinates younger than 30 days are used as stored, older ones are refetched
  // by the place id with a one-off token (one billed details request, like a normal pick).
  const selectRecent = async (entry: RecentLocation) => {
    if (hasFreshCoordinates(entry)) {
      touch(entry.placeId)
      finish({ coordinates: { latitude: entry.lat, longitude: entry.lng }, label: entry.label })
      return
    }

    if (!isOnline || isResolving || isCoolingDown) {
      return
    }

    setIsResolving(true)
    setSelectionError(null)

    try {
      const details = await getLocationDetails(entry.placeId, {
        SessionToken: Crypto.randomUUID(),
        LanguageCode: languageCode,
      })
      const coordinates = toCoordinates(details)
      const now = new Date().toISOString()

      // Google may return a new id for the place – the refresh updates it as well.
      upsert(
        {
          ...entry,
          placeId: details.placeId,
          lat: coordinates.latitude,
          lng: coordinates.longitude,
          fetchedAt: now,
          lastUsedAt: now,
        },
        entry.placeId,
      )
      finish({ coordinates, label: entry.label })
    } catch (error) {
      const kind = failSelection(error)

      // The place is gone or changed its id – drop it and let the user search for it again.
      if (kind === 'notFound' || kind === 'invalid') {
        remove(entry.placeId)
        setQuery(entry.label)
      }
    } finally {
      setIsResolving(false)
    }
  }

  const getStatus = (): LocationSearchStatus => {
    if (!isOnline) {
      return 'offline'
    }

    if (query.trim() === '') {
      return 'recent'
    }

    if (!suggestions.isQueryLongEnough) {
      return 'tooShort'
    }

    if (isCoolingDown) {
      return 'cooldown'
    }

    if (suggestions.isLoading) {
      return 'loading'
    }

    // An invalid request (400) shows nothing, like an empty result.
    if (suggestions.errorKind === 'invalid') {
      return 'empty'
    }

    if (suggestions.errorKind) {
      return 'unavailable'
    }

    return suggestions.suggestions.length > 0 ? 'results' : 'empty'
  }

  return {
    isOpen,
    open,
    close,
    query,
    changeQuery,
    status: getStatus(),
    suggestions: suggestions.suggestions,
    recent: recent.slice(0, RECENT_VISIBLE_LIMIT),
    hasHydrated,
    isOnline,
    isResolving,
    selectionError,
    selectSuggestion: (suggestion: LocationSuggestionResponse) => void selectSuggestion(suggestion),
    selectRecent: (entry: RecentLocation) => void selectRecent(entry),
    // Drops the entry from the stored history, not just from the list.
    removeRecent: (placeId: string) => remove(placeId),
  }
}

export type LocationSearchState = ReturnType<typeof useLocationSearch>
