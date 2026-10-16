import { isNotFoundError, retryUnlessNotFound } from '@/shared/api/errors'

import { useGetVenueDetails } from '../api/generated/venuesApi'

import { toVenueDetails } from './venueDetails'

// One venue for the details screen. A 404 (unknown or deleted venue) is not retried.
export function useVenueDetails(venueId: string) {
  const query = useGetVenueDetails(venueId, {
    query: { select: toVenueDetails, retry: retryUnlessNotFound },
  })

  return {
    venue: query.data,
    isPending: query.isPending,
    isNotFound: !query.data && isNotFoundError(query.error),
    // A failed refresh keeps the loaded venue on screen.
    isLoadError: query.isError && !query.data,
    isRefetching: query.isRefetching,
    refetch: () => void query.refetch(),
  }
}
