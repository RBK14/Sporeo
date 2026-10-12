import { useGetAdminLeagueDetails, useGetAdminLeagues } from '@/features/leagues/api/generated/leaguesApi'
import { useGetAdminSports } from '@/features/sports/api/generated/sportsApi'
import { useGetAdminVenueDetails } from '@/features/venues/api/generated/venuesApi'

import { type FixturesFilters } from './fixturesSearch'
import { LOOKUP_STALE_TIME_MS } from './useVenueOptions'
import { type VenueOption } from './venueOption'

// The largest page the API returns. Sports and leagues of one sport are expected to fit in it.
const LOOKUP_PAGE_SIZE = 100

export interface LookupOption {
  id: string
  name: string
}

export interface SeasonOption extends LookupOption {
  isCurrent: boolean
}

const toLookupOptions = ({ items }: { items: LookupOption[] }): LookupOption[] =>
  items.map(({ id, name }) => ({ id, name }))

// Options of the sport → league → season pickers and the label of the selected venue – used by the filters and the
// create form. Each level is loaded only once its parent is selected.
export const useFixtureFilterOptions = ({
  sportId,
  leagueId,
  seasonId,
  venueId,
}: Pick<FixturesFilters, 'sportId' | 'leagueId' | 'seasonId' | 'venueId'>) => {
  const sports = useGetAdminSports(
    { PageSize: LOOKUP_PAGE_SIZE },
    { query: { select: toLookupOptions, staleTime: LOOKUP_STALE_TIME_MS } },
  )

  const leagues = useGetAdminLeagues(
    { SportId: sportId, PageSize: LOOKUP_PAGE_SIZE },
    { query: { enabled: sportId !== undefined, select: toLookupOptions, staleTime: LOOKUP_STALE_TIME_MS } },
  )

  // There is no seasons list endpoint – a league's details contain all of its seasons, deleted ones included.
  const seasons = useGetAdminLeagueDetails(leagueId ?? '', {
    query: {
      enabled: leagueId !== undefined,
      select: (league): SeasonOption[] =>
        league.seasons
          .filter((season) => !season.audit.isDeleted || season.id === seasonId)
          .map(({ id, name, isCurrent }) => ({ id, name, isCurrent })),
      staleTime: LOOKUP_STALE_TIME_MS,
    },
  })

  const selectedVenue = useGetAdminVenueDetails(venueId ?? '', {
    query: {
      enabled: venueId !== undefined,
      select: (venue): VenueOption => ({ id: venue.id, name: venue.name, city: venue.address?.city ?? null }),
      staleTime: LOOKUP_STALE_TIME_MS,
    },
  })

  return {
    sports: sports.data ?? [],
    leagues: leagues.data ?? [],
    seasons: seasons.data ?? [],
    selectedVenue: selectedVenue.data ?? null,
    isSelectedVenueLoading: selectedVenue.isLoading,
  }
}
