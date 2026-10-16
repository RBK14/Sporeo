import { DETAILS_QUERY_OPTIONS, toDetailsState } from '@/shared/api/detailsQuery'

import { useGetVenueDetails } from '../api/generated/venuesApi'

import { toVenueDetails } from './venueDetails'

// One venue for the details screen.
export function useVenueDetails(venueId: string) {
  const query = useGetVenueDetails(venueId, {
    query: { select: toVenueDetails, ...DETAILS_QUERY_OPTIONS },
  })

  const { data, ...state } = toDetailsState(query)
  return { venue: data, ...state }
}
