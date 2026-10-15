import { useGetActiveLeagues } from '@/features/leagues/api/generated/leaguesApi'
import { type ActiveLeagueResponse } from '@/features/leagues/api/generated/models'
import { useGetActiveSports } from '@/features/sports/api/generated/sportsApi'
import { type ActiveSportResponse } from '@/features/sports/api/generated/models'
import { type ChipOption } from '@/shared/components/ChipSelect'

// Sports and leagues change rarely.
const LOOKUP_STALE_TIME_MS = 5 * 60_000

const toOptions = (items: (ActiveSportResponse | ActiveLeagueResponse)[]): ChipOption[] =>
  items.map(({ id, name }) => ({ value: id, label: name }))

// Options for the sport and league filters; leagues load once a sport is picked.
export function useFixtureFilterOptions(sportId: string | null) {
  const sports = useGetActiveSports({ query: { staleTime: LOOKUP_STALE_TIME_MS, select: toOptions } })
  const leagues = useGetActiveLeagues(
    { SportId: sportId ?? undefined },
    { query: { enabled: sportId !== null, staleTime: LOOKUP_STALE_TIME_MS, select: toOptions } },
  )

  return {
    sportOptions: sports.data ?? [],
    leagueOptions: sportId ? (leagues.data ?? []) : [],
  }
}
