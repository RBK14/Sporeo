import { useEffect } from 'react'
import { getRouteApi } from '@tanstack/react-router'

import { getProblemKind } from '@/shared/api/problemKind'
import { useFeedbackSnackbar } from '@/shared/hooks/useFeedbackSnackbar'

import { useGetAdminVenueDetails } from '../api/generated/venuesApi'
import { fromVenueDetails, toVenueDetails } from './mapVenues'
import { useVenueDialogs } from './useVenueDialogs'

const venueDetailsRoute = getRouteApi('/venues/$venueId')

// A malformed id in the URL is rejected with 400 – for the user it is the same as a missing venue.
const isMissingVenue = (error: Parameters<typeof getProblemKind>[0]) => {
  const kind = getProblemKind(error)
  return kind === 'notFound' || kind === 'validation'
}

// ViewModel of the venue details page. Owns:
//  - server state via React Query: the venue (a soft-deleted one included, so it stays on the page in its deleted
//    state),
//  - the venue action dialogs via useVenueDialogs (shared with the venues list) and their success messages.
export const useVenueDetailsViewModel = () => {
  const { venueId } = venueDetailsRoute.useParams()
  const navigate = venueDetailsRoute.useNavigate()
  const feedback = useFeedbackSnackbar()
  const dialogs = useVenueDialogs(feedback.show)

  const { data, error, isLoading, isError, isFetching, refetch } = useGetAdminVenueDetails(venueId, {
    query: {
      select: toVenueDetails,
      // A missing venue will not appear on retry – show the not-found state right away.
      retry: (failureCount, error) => !isMissingVenue(error) && failureCount < 3,
    },
  })

  // The API resolves an id regardless of its letter case, but the queries are keyed by the URL – a non-canonical id
  // (e.g. an uppercase link) is replaced, so the invalidation after a change, keyed by the API id, reaches this page.
  useEffect(() => {
    if (data && data.id !== venueId) {
      void navigate({ params: { venueId: data.id }, replace: true })
    }
  }, [data, venueId, navigate])

  return {
    venue: data,
    // What the venue actions and dialogs need to know about the venue.
    venueTarget: data && fromVenueDetails(data),
    isLoading,
    isNotFound: !data && !!error && isMissingVenue(error),
    // The venue cannot be shown at all.
    isLoadError: isError && !data,
    // A background refetch (e.g. after a change) failed – the loaded data stays visible but may be outdated.
    isStale: isError && !!data,
    isFetching,
    retry: () => void refetch(),

    dialogs,
    feedback,
  }
}
