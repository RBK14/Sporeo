import * as Crypto from 'expo-crypto'
import { useNetworkState } from 'expo-network'
import { useCallback, useEffect, useState } from 'react'
import { BackHandler, Keyboard } from 'react-native'
import { useTranslation } from 'react-i18next'

import { type Coordinates } from '@/shared/hooks/useDeviceLocation'
import { toCoordinates } from '@/shared/utils/geo'

import { getLocationDetails } from '../api/generated/locationsApi'
import { type LocationSuggestionResponse } from '../api/generated/models'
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

interface ResolvePlaceOptions {
  placeId: string
  sessionToken: string
  label: string
  secondaryLabel?: string
  // The history entry the result replaces – Google may return a new id for the place.
  replacedPlaceId?: string
}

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

  // Fetches the coordinates of a place, saves it to the history and finishes the search.
  // Resolves to the error kind of a failed pick, or null.
  const resolvePlace = async ({
    placeId,
    sessionToken,
    label,
    secondaryLabel,
    replacedPlaceId,
  }: ResolvePlaceOptions): Promise<LocationSearchErrorKind | null> => {
    setIsResolving(true)
    setSelectionError(null)

    try {
      const details = await getLocationDetails(placeId, { SessionToken: sessionToken, LanguageCode: languageCode })
      // The API may serialize the coordinates as numeric strings.
      const coordinates = toCoordinates(details.latitude, details.longitude)

      if (!coordinates) {
        setSelectionError('unavailable')
        return 'unavailable'
      }

      const now = new Date().toISOString()
      upsert(
        {
          placeId: details.placeId,
          label,
          secondaryLabel,
          lat: coordinates.latitude,
          lng: coordinates.longitude,
          fetchedAt: now,
          lastUsedAt: now,
        },
        replacedPlaceId,
      )
      finish({ coordinates, label })
      return null
    } catch (error) {
      return failSelection(error)
    } finally {
      setIsResolving(false)
    }
  }

  // Ends the session whatever the result; on failure the dropdown stays open and
  // a retry runs in a new session (the list is refreshed with a new token).
  const selectSuggestion = async (suggestion: LocationSuggestionResponse) => {
    if (isResolving || isCoolingDown) {
      return
    }

    try {
      await resolvePlace({
        placeId: suggestion.placeId,
        // An idle session has been dropped by Google – the pick is billed on its own then.
        sessionToken: session.getActiveToken() ?? Crypto.randomUUID(),
        label: suggestion.mainText,
        secondaryLabel: suggestion.secondaryText ?? undefined,
      })
    } finally {
      endSession()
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

    const kind = await resolvePlace({
      placeId: entry.placeId,
      sessionToken: Crypto.randomUUID(),
      label: entry.label,
      secondaryLabel: entry.secondaryLabel,
      replacedPlaceId: entry.placeId,
    })

    // The place is gone or changed its id – drop it and let the user search for it again.
    if (kind === 'notFound' || kind === 'invalid') {
      remove(entry.placeId)
      setQuery(entry.label)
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
