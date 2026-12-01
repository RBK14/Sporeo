// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useRevokeAllSessions } from '../api/generated/authApi'
import { endSession } from '../session/authSession'

// Revokes the refresh tokens of every device of the user, then ends the session here too. The other tabs follow
// through the storage event; access tokens already issued elsewhere stay valid until they expire.
export const useSignOutEverywhere = () => {
  const mutation = useRevokeAllSessions({ mutation: { onSuccess: () => endSession(null) } })

  return {
    isPending: mutation.isPending,
    isFailed: mutation.isError,
    reset: mutation.reset,
    signOutEverywhere: () => mutation.mutate(),
  }
}
