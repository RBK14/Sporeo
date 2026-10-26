import { useEffect } from 'react'
import { getRouteApi } from '@tanstack/react-router'
import { keepPreviousData } from '@tanstack/react-query'

import { hasActiveFilters } from '@/shared/model/filterSearch'
import { useFeedbackSnackbar } from '@/shared/hooks/useFeedbackSnackbar'

import { useGetAdminVenues } from '../api/generated/venuesApi'
import { mapVenues } from './mapVenues'
import { toVenuesParams } from './toVenuesParams'
import { useVenueDialogs } from './useVenueDialogs'
import { isNeedsReviewFilter, NEEDS_REVIEW_STATUSES, type VenuesFilters } from './venuesSearch'

const venuesRoute = getRouteApi('/_app/venues/')

// ViewModel of the venues page. Owns:
//  - server state via React Query (every change is a single mutation followed by invalidation – no draft),
//  - paging and filters via URL search params,
//  - the open dialog via useVenueDialogs (shared with the details page) and its success messages via
//    useFeedbackSnackbar.
// The create, edit and location forms have their own ViewModels, mounted only while open.
export const useVenuesViewModel = () => {
  const navigate = venuesRoute.useNavigate()
  const search = venuesRoute.useSearch()
  const feedback = useFeedbackSnackbar()
  const dialogs = useVenueDialogs(feedback.show)

  const { data, isLoading, isError, isFetching, isPlaceholderData, refetch } = useGetAdminVenues(
    toVenuesParams(search),
    { query: { select: mapVenues, placeholderData: keepPreviousData } },
  )

  const lastPage = data ? Math.max(1, Math.ceil(data.totalCount / search.pageSize)) : undefined

  // A page beyond the end (stale link, narrower filters, last venue of a page deleted) is replaced with the last one.
  useEffect(() => {
    if (lastPage !== undefined && !isPlaceholderData && search.page > lastPage) {
      void navigate({ search: (prev) => ({ ...prev, page: lastPage }), replace: true })
    }
  }, [lastPage, isPlaceholderData, search.page, navigate])

  // Any filter change starts again from the first page.
  const changeFilters = (patch: Partial<VenuesFilters>) =>
    void navigate({ search: (prev) => ({ ...prev, ...patch, page: 1 }) })

  const isNeedsReview = isNeedsReviewFilter(search.geocoding)

  return {
    venues: data,
    isLoading,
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
    changeFilters,
    // The "needs review" shortcut sets the geocoding filter; clicking it again clears that filter.
    isNeedsReview,
    toggleNeedsReview: () => changeFilters({ geocoding: isNeedsReview ? undefined : [...NEEDS_REVIEW_STATUSES] }),
    clearFilters: () => void navigate({ search: ({ pageSize }) => ({ page: 1, pageSize }) }),
    changePage: (page: number) => void navigate({ search: (prev) => ({ ...prev, page }) }),
    changePageSize: (pageSize: number) => void navigate({ search: (prev) => ({ ...prev, page: 1, pageSize }) }),
    retry: () => void refetch(),

    dialogs,
    feedback,
  }
}
