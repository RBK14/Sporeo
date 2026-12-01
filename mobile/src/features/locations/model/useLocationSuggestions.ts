// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useEffect } from 'react'

import { useDebouncedValue } from '@/shared/hooks/useDebouncedValue'

import { useAutocompleteLocations } from '../api/generated/locationsApi'
import { useLocationSearchCooldownStore } from '../stores/locationSearchCooldownStore'

import { classifyLocationError, getRetryAfterMs } from './locationSearchErrors'

const DEBOUNCE_MS = 350
export const MIN_QUERY_LENGTH = 3

interface UseLocationSuggestionsOptions {
  query: string
  sessionToken: string | null
  languageCode: string
  // False while the dropdown is closed, offline or during a 429 cooldown.
  canSearch: boolean
  ensureToken: () => void
}

// Suggestions for the typed text: debounced, from 3 characters, within one search session.
export function useLocationSuggestions({
  query,
  sessionToken,
  languageCode,
  canSearch,
  ensureToken,
}: UseLocationSuggestionsOptions) {
  const input = useDebouncedValue(query.trim(), DEBOUNCE_MS)
  const isQueryLongEnough = input.length >= MIN_QUERY_LENGTH
  const isEnabled = canSearch && isQueryLongEnough && sessionToken !== null
  const block = useLocationSearchCooldownStore((state) => state.block)

  // The token is created by the first request of a search, not by opening the dropdown.
  // Runs again after the session ended (a failed details request), so the list stays usable.
  useEffect(() => {
    if (canSearch && isQueryLongEnough) {
      ensureToken()
    }
  }, [canSearch, isQueryLongEnough, input, sessionToken, ensureToken])

  // The key holds the text, the token and the language, so cached results never cross sessions.
  // The previous request is aborted through the query signal once its key is no longer observed,
  // and without placeholder data the list never shows results of another text.
  const suggestionsQuery = useAutocompleteLocations(
    { Input: input, SessionToken: sessionToken ?? '', LanguageCode: languageCode },
    // The next keystroke sends a new request anyway.
    { query: { enabled: isEnabled, retry: false } },
  )

  const { error, isPending, isFetching } = suggestionsQuery

  useEffect(() => {
    if (error && classifyLocationError(error) === 'tooManyRequests') {
      block(getRetryAfterMs(error))
    }
  }, [error, block])

  // The token is set by the effect above, a render after the debounce settles.
  const isWaitingForToken = canSearch && isQueryLongEnough && sessionToken === null
  // A refetch after an error (e.g. once a cooldown ends) keeps the old error until it answers.
  const isRequestInFlight = isEnabled && (isPending || isFetching)

  return {
    // What the user typed is not sent yet (debounce, no token) or the request is in flight.
    isLoading:
      query.trim().length >= MIN_QUERY_LENGTH && (query.trim() !== input || isWaitingForToken || isRequestInFlight),
    suggestions: isEnabled ? (suggestionsQuery.data ?? []) : [],
    errorKind: isEnabled && error && !isFetching ? classifyLocationError(error) : null,
    isQueryLongEnough: query.trim().length >= MIN_QUERY_LENGTH,
  }
}
