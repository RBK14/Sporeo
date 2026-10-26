import { useEffect, useState } from 'react'
import { getRouteApi } from '@tanstack/react-router'
import { keepPreviousData } from '@tanstack/react-query'

import { useProviderFilter } from '@/features/providers/model/useProviderFilter'
import { hasActiveFilters } from '@/shared/model/filterSearch'
import { useFeedbackSnackbar } from '@/shared/hooks/useFeedbackSnackbar'

import { useGetAdminFixtures } from '../api/generated/fixturesApi'
import { type FixturesFilters } from './fixturesSearch'
import { mapFixtures } from './mapFixtures'
import { toFixturesParams } from './toFixturesParams'
import { useFixtureDialogs } from './useFixtureDialogs'
import { useFixtureFilterOptions } from './useFixtureFilterOptions'
import { useVenueOptions } from './useVenueOptions'

const fixturesRoute = getRouteApi('/_app/fixtures/')

// ViewModel of the fixtures page. Owns:
//  - server state via React Query (every change is a single mutation followed by invalidation – no draft),
//  - paging and filters via URL search params,
//  - the dialog opened for a row via useFixtureDialogs (shared with the details page) and its success messages via
//    useFeedbackSnackbar.
// The edit form has its own ViewModel (useFixtureEditViewModel), mounted only while the dialog is open.
export const useFixturesViewModel = () => {
  const navigate = fixturesRoute.useNavigate()
  const search = fixturesRoute.useSearch()
  const feedback = useFeedbackSnackbar()
  const dialogs = useFixtureDialogs(feedback.show)
  const [venueFilterInput, setVenueFilterInput] = useState('')
  // Never reset, so reopening the picker shows the cached options right away.
  const [isVenuePickerOpen, setVenuePickerOpen] = useState(false)

  const filterOptions = useFixtureFilterOptions(search)
  const venueFilterOptions = useVenueOptions(venueFilterInput, isVenuePickerOpen)
  const providerFilter = useProviderFilter(search.provider)

  const { data, isLoading, isError, isFetching, isPlaceholderData, refetch } = useGetAdminFixtures(
    toFixturesParams({ ...search, provider: providerFilter.providerKey }),
    { query: { enabled: providerFilter.isReady, select: mapFixtures, placeholderData: keepPreviousData } },
  )

  const lastPage = data ? Math.max(1, Math.ceil(data.totalCount / search.pageSize)) : undefined

  // A page beyond the end (stale link, narrower filters) is replaced with the last existing one.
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
  const changeFilters = (patch: Partial<FixturesFilters>) =>
    void navigate({ search: (prev) => ({ ...prev, ...patch, page: 1 }) })

  return {
    fixtures: data,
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
    hasActiveFilters: hasActiveFilters(search),
    providers: providerFilter.providers,
    ...filterOptions,
    venueOptions: venueFilterOptions.venueOptions,
    isVenuesLoading: venueFilterOptions.isLoading,
    changeVenueInput: setVenueFilterInput,
    openVenuePicker: () => setVenuePickerOpen(true),
    changeFilters,
    // Leagues and seasons belong to the selected parent, so they are cleared with it.
    changeSport: (sportId?: string) => changeFilters({ sportId, leagueId: undefined, seasonId: undefined }),
    changeLeague: (leagueId?: string) => changeFilters({ leagueId, seasonId: undefined }),
    clearFilters: () => void navigate({ search: ({ pageSize }) => ({ page: 1, pageSize }) }),
    changePage: (page: number) => void navigate({ search: (prev) => ({ ...prev, page }) }),
    changePageSize: (pageSize: number) => void navigate({ search: (prev) => ({ ...prev, page: 1, pageSize }) }),
    retry: () => void refetch(),

    dialogs,
    feedback,
  }
}
