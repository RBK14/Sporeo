import { useEffect } from 'react'
import { getRouteApi } from '@tanstack/react-router'
import { keepPreviousData } from '@tanstack/react-query'

import { useProviderFilter } from '@/features/providers/model/useProviderFilter'
import { hasActiveFilters } from '@/shared/model/filterSearch'
import { useFeedbackSnackbar } from '@/shared/hooks/useFeedbackSnackbar'

import { useGetAdminLeagues } from '../api/generated/leaguesApi'
import { type LeaguesFilters } from './leaguesSearch'
import { mapLeagues } from './mapLeagues'
import { toLeaguesParams } from './toLeaguesParams'
import { useLeagueDialogs } from './useLeagueDialogs'
import { useSportOptions } from './useSportOptions'

const leaguesRoute = getRouteApi('/_app/leagues/')

// ViewModel of the leagues page. Owns:
//  - server state via React Query (every change is a single mutation followed by invalidation – no draft),
//  - paging and filters via URL search params,
//  - the open dialog via useLeagueDialogs (shared with the details page) and its success messages via
//    useFeedbackSnackbar.
// The create and edit forms have their own ViewModel (useLeagueFormViewModel), mounted only while open.
export const useLeaguesViewModel = () => {
  const navigate = leaguesRoute.useNavigate()
  const search = leaguesRoute.useSearch()
  const feedback = useFeedbackSnackbar()
  const dialogs = useLeagueDialogs(feedback.show)
  const sportOptions = useSportOptions({ selectedSportId: search.sportId })
  const providerFilter = useProviderFilter(search.provider)

  const { data, isLoading, isError, isFetching, isPlaceholderData, refetch } = useGetAdminLeagues(
    toLeaguesParams({ ...search, provider: providerFilter.providerKey }),
    { query: { enabled: providerFilter.isReady, select: mapLeagues, placeholderData: keepPreviousData } },
  )

  const lastPage = data ? Math.max(1, Math.ceil(data.totalCount / search.pageSize)) : undefined

  // A page beyond the end (stale link, narrower filters, last league of a page deleted) is replaced with the last one.
  useEffect(() => {
    if (lastPage !== undefined && !isPlaceholderData && search.page > lastPage) {
      void navigate({ search: (prev) => ({ ...prev, page: lastPage }), replace: true })
    }
  }, [lastPage, isPlaceholderData, search.page, navigate])

  // A provider missing from the list (e.g. an old link with a provider name) is dropped from the URL.
  useEffect(() => {
    if (providerFilter.isSelectedUnknown) {
      void navigate({ search: (prev) => ({ ...prev, provider: undefined }), replace: true })
    }
  }, [providerFilter.isSelectedUnknown, navigate])

  // Any filter change starts again from the first page.
  const changeFilters = (patch: Partial<LeaguesFilters>) =>
    void navigate({ search: (prev) => ({ ...prev, ...patch, page: 1 }) })

  return {
    leagues: data,
    // The list waits while the provider selected in the URL is being checked.
    isLoading: isLoading || !providerFilter.isReady,
    // The requested page cannot be shown (previous page data is only a placeholder while the next page loads).
    isLoadError: isError && (!data || isPlaceholderData),
    // A background refetch (e.g. after a change) failed – the loaded data stays visible but may be outdated.
    isStale: isError && !!data && !isPlaceholderData,
    // Shown in the toolbar; unknown while the previous filters' page is only a placeholder, so their count is not
    // shown for the new ones.
    totalCount: isPlaceholderData ? undefined : data?.totalCount,
    isFetching,

    search,
    sportOptions,
    hasActiveFilters: hasActiveFilters(search),
    providers: providerFilter.providers,
    changeFilters,
    clearFilters: () => void navigate({ search: ({ pageSize }) => ({ page: 1, pageSize }) }),
    changePage: (page: number) => void navigate({ search: (prev) => ({ ...prev, page }) }),
    changePageSize: (pageSize: number) => void navigate({ search: (prev) => ({ ...prev, page: 1, pageSize }) }),
    retry: () => void refetch(),

    dialogs,
    feedback,
  }
}
