// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useGetAdminLeagueDetails, useGetAdminLeagues } from '@/features/leagues/api/generated/leaguesApi'
import { useGetAdminSports } from '@/features/sports/api/generated/sportsApi'
import { useGetAdminVenueDetails } from '@/features/venues/api/generated/venuesApi'
import { SNACKBAR_ERRORS } from '@/shared/api/apiError'
import { LOOKUP_PAGE_SIZE, LOOKUP_STALE_TIME_MS, type LookupOption, toLookupOptions } from '@/shared/model/lookup'

import { type FixturesFilters } from './fixturesSearch'
import { type VenueOption } from './venueOption'

export interface SeasonOption extends LookupOption {
  isCurrent: boolean
}

// Options of the sport → league → season pickers and the label of the selected venue – used by the filters and the
// create form. Each level is loaded only once its parent is selected. A failed list of options is reported in the
// snackbar; the season and venue looked up by an id from the URL fail quietly (e.g. a stale link).
export const useFixtureFilterOptions = ({
  sportId,
  leagueId,
  seasonId,
  venueId,
}: Pick<FixturesFilters, 'sportId' | 'leagueId' | 'seasonId' | 'venueId'>) => {
  const sports = useGetAdminSports(
    { PageSize: LOOKUP_PAGE_SIZE },
    { query: { select: toLookupOptions, staleTime: LOOKUP_STALE_TIME_MS, meta: SNACKBAR_ERRORS } },
  )

  const leagues = useGetAdminLeagues(
    { SportId: sportId, PageSize: LOOKUP_PAGE_SIZE },
    {
      query: {
        enabled: sportId !== undefined,
        select: toLookupOptions,
        staleTime: LOOKUP_STALE_TIME_MS,
        meta: SNACKBAR_ERRORS,
      },
    },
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
