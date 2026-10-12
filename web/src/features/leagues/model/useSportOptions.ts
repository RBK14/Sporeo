import { useGetAdminSports } from '@/features/sports/api/generated/sportsApi'
import { LOOKUP_PAGE_SIZE, LOOKUP_STALE_TIME_MS, type LookupOption, toLookupOptions } from '@/shared/model/lookup'

// Sports offered by the sport filter of the leagues list and the sport picker of the create form. Deleted sports are
// not returned by default – no league can be created under them.
export const useSportOptions = (isEnabled = true): LookupOption[] => {
  const { data } = useGetAdminSports(
    { PageSize: LOOKUP_PAGE_SIZE },
    { query: { enabled: isEnabled, select: toLookupOptions, staleTime: LOOKUP_STALE_TIME_MS } },
  )

  return data ?? []
}
