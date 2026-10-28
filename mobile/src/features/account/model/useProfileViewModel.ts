import { router } from 'expo-router'
import { useState } from 'react'

import { useGetUserProfile, useRevokeAllSessions } from '@/features/auth/api/generated/authApi'
import { endSession, signOut } from '@/features/auth/session/authSession'
import { useAuthStore } from '@/features/auth/stores/authStore'
import { type ApiError, retryTransientFailures } from '@/shared/api/apiError'
import { toDetailsState } from '@/shared/api/detailsQuery'
import { IdentityErrorCode } from '@/shared/api/generated/errors/identity/models'
import { notify } from '@/shared/feedback/feedbackStore'

import { accountHrefs } from './accountRoutes'

// The profile is created from the registration event moments after sign-up, and is a 404 (Profile.NotFound) until
// then – so a fresh account asks again a few times besides the transient failures.
const PROFILE_CREATION_RETRIES = 3

const retryUntilProfileCreated = (failureCount: number, error: ApiError) =>
  retryTransientFailures(failureCount, error) ||
  (error.code === IdentityErrorCode.ProfileNotFound && failureCount < PROFILE_CREATION_RETRIES)

// ViewModel of the profile screen. A guest gets the invitation to sign in; the screen stays public, so the header's
// avatar leads here for everyone. The account actions do not wait for the profile: signing out works also when it
// cannot be loaded.
export const useProfileViewModel = () => {
  const isSignedIn = useAuthStore((state) => state.status === 'authenticated')
  // From the access token: unknown until the first refresh after start.
  const email = useAuthStore((state) => state.user?.email ?? null)
  const query = useGetUserProfile({ query: { enabled: isSignedIn, retry: retryUntilProfileCreated } })
  const profile = toDetailsState(query)
  const [isSignOutEverywhereOpen, setIsSignOutEverywhereOpen] = useState(false)

  const revokeAllSessions = useRevokeAllSessions({
    mutation: {
      // Access tokens already issued elsewhere stay valid until they expire (at most 10 minutes).
      onSuccess: () => {
        setIsSignOutEverywhereOpen(false)
        endSession(null)
        notify.info('account.signOutEverywhere.done')
      },
    },
  })

  return {
    isSignedIn,
    email,
    profile: profile.data,
    // In place of the name on the profile card; the rest of the screen stays usable.
    profileError: profile.loadError,
    isRetryingProfile: profile.isRetrying,
    retryProfile: profile.retry,
    isRefreshing: profile.isRefetching,
    refresh: profile.refresh,
    signOut: () => void signOut(),
    openDeleteAccount: () => router.push(accountHrefs.deleteAccount),
    signOutEverywhere: {
      isOpen: isSignOutEverywhereOpen,
      isPending: revokeAllSessions.isPending,
      failure: revokeAllSessions.error ?? undefined,
      open: () => {
        revokeAllSessions.reset()
        setIsSignOutEverywhereOpen(true)
      },
      close: () => setIsSignOutEverywhereOpen(false),
      confirm: () => revokeAllSessions.mutate(),
    },
  }
}
