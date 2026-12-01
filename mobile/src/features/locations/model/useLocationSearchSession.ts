// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import * as Crypto from 'expo-crypto'
import { useCallback, useEffect, useRef, useState } from 'react'
import { AppState } from 'react-native'

// Google drops an idle session anyway – start a new one after this long without typing.
const SESSION_IDLE_TIMEOUT_MS = 3 * 60 * 1000

// One token per search, from the first suggestions request to the details request of the picked place.
// Every suggestions request of a session is then free and only the details request is billed.
// Never persisted and never reused across sessions; crypto.randomUUID() is not guaranteed in React Native.
export function useLocationSearchSession() {
  // State feeds the query key, the ref answers synchronously inside handlers.
  const [token, setToken] = useState<string | null>(null)
  const tokenRef = useRef<string | null>(null)
  const lastActivityRef = useRef(0)

  const isIdle = () => Date.now() - lastActivityRef.current >= SESSION_IDLE_TIMEOUT_MS

  // Before a suggestions request: keeps the current session alive or starts a new one.
  const ensureToken = useCallback(() => {
    if (tokenRef.current === null || isIdle()) {
      tokenRef.current = Crypto.randomUUID()
      setToken(tokenRef.current)
    }

    lastActivityRef.current = Date.now()
  }, [])

  // For the details request of a picked suggestion: null once the session has gone idle,
  // as Google has dropped it by then.
  const getActiveToken = (): string | null => (isIdle() ? null : tokenRef.current)

  // After the details request (whatever its result) or when the search is abandoned.
  const endSession = useCallback(() => {
    tokenRef.current = null
    setToken(null)
  }, [])

  // Back from the background after a long break – the session has expired on Google's side.
  useEffect(() => {
    const subscription = AppState.addEventListener('change', (status) => {
      if (status === 'active' && tokenRef.current !== null && isIdle()) {
        endSession()
      }
    })

    return () => subscription.remove()
  }, [endSession])

  return { token, getActiveToken, ensureToken, endSession }
}
