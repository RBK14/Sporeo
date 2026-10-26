import { useEffect, useReducer, useState } from 'react'
import { useTranslation } from 'react-i18next'
import { getRouteApi, useBlocker } from '@tanstack/react-router'
import { keepPreviousData, useQueryClient } from '@tanstack/react-query'

import { getGetAdminDashboardQueryKey } from '@/features/dashboard/api/generated/dashboardApi'

import { getGetCatalogQueryKey, useGetCatalog, useUpdateMonitoring } from '../api/generated/catalogsApi'
import { type CatalogLeague, type CatalogSport } from './catalog.types'
import { mapCatalog } from './mapCatalog'
import {
  buildUpdateMonitoringRequest,
  emptyMonitoringDraft,
  getChangesCount,
  isLeagueChanged,
  isLeagueMonitored,
  monitoringDraftReducer,
} from './monitoringDraft'

// The catalog comes from a provider cache on the API side, so it rarely changes within a minute.
const CATALOG_STALE_TIME_MS = 60_000

const catalogRoute = getRouteApi('/_app/catalog')

export type SaveErrorKind = 'conflict' | 'unknown'

// ViewModel of the catalog page. Owns:
//  - server state via React Query (never copied – the draft only overrides it in the view),
//  - pagination via URL search params,
//  - unsaved monitoring changes in a local reducer that lives as long as the page.
export const useCatalogViewModel = () => {
  const { t } = useTranslation()
  const queryClient = useQueryClient()
  const navigate = catalogRoute.useNavigate()
  const { page, pageSize } = catalogRoute.useSearch()

  const [draft, dispatch] = useReducer(monitoringDraftReducer, emptyMonitoringDraft)
  const [isSaveSuccessVisible, setSaveSuccessVisible] = useState(false)

  const { data, isLoading, isError, isFetching, isPlaceholderData, refetch } = useGetCatalog(
    { PageNumber: page, PageSize: pageSize },
    { query: { select: mapCatalog, placeholderData: keepPreviousData, staleTime: CATALOG_STALE_TIME_MS } },
  )

  const updateMonitoring = useUpdateMonitoring({
    mutation: {
      onSuccess: async () => {
        // The mutation stays pending until the refetch finishes, so the switches never flash their old values.
        await Promise.all([
          queryClient.invalidateQueries({ queryKey: getGetCatalogQueryKey() }),
          queryClient.invalidateQueries({ queryKey: getGetAdminDashboardQueryKey() }),
        ])
        dispatch({ type: 'reset' })
        setSaveSuccessVisible(true)
      },
      onError: (error) => {
        // A conflict means the catalog changed meanwhile – reload it so `sync` updates the draft's ids and statuses.
        if (error.response?.status === 409) {
          void queryClient.invalidateQueries({ queryKey: getGetCatalogQueryKey() })
        }
      },
    },
  })

  const changesCount = getChangesCount(draft)
  const lastPage = data ? Math.max(1, Math.ceil(data.totalCount / pageSize)) : undefined

  // Keeps the draft's snapshots in line with every freshly loaded page.
  useEffect(() => {
    if (data && !isPlaceholderData) {
      dispatch({ type: 'sync', sports: data.sports })
    }
  }, [data, isPlaceholderData])

  // A page beyond the end (stale link, smaller catalog) is replaced with the last existing one.
  useEffect(() => {
    if (lastPage !== undefined && !isPlaceholderData && page > lastPage) {
      void navigate({ search: (prev) => ({ ...prev, page: lastPage }), replace: true })
    }
  }, [lastPage, isPlaceholderData, page, navigate])

  // Paging stays within the page and keeps the draft; leaving the page would lose it.
  useBlocker({
    shouldBlockFn: ({ current, next }) =>
      changesCount > 0 && current.pathname !== next.pathname && !window.confirm(t('catalog.unsavedChanges')),
    enableBeforeUnload: () => changesCount > 0,
  })

  const saveErrorKind: SaveErrorKind | undefined = updateMonitoring.error
    ? updateMonitoring.error.response?.status === 409
      ? 'conflict'
      : 'unknown'
    : undefined

  return {
    catalog: data,
    isLoading,
    // The requested page cannot be shown (previous page data is only a placeholder while the next page loads).
    isLoadError: isError && (!data || isPlaceholderData),
    // A background refetch (e.g. after a save) failed – the loaded data stays visible but may be outdated.
    isStale: isError && !!data && !isPlaceholderData,
    isFetching,
    page,
    pageSize,

    changesCount,
    isSaving: updateMonitoring.isPending,
    saveErrorKind,
    isSaveSuccessVisible,
    isLeagueMonitored: (league: CatalogLeague) => isLeagueMonitored(draft, league),
    isLeagueChanged: (league: CatalogLeague) => isLeagueChanged(draft, league),

    toggleLeague: (sport: CatalogSport, league: CatalogLeague, isMonitored: boolean) => {
      // A failed save refers to the previous draft, not to the edited one.
      if (updateMonitoring.isError) {
        updateMonitoring.reset()
      }
      dispatch({ type: 'toggle', sport, league, isMonitored })
    },
    discardChanges: () => {
      dispatch({ type: 'reset' })
      updateMonitoring.reset()
    },
    saveChanges: () => updateMonitoring.mutate({ data: buildUpdateMonitoringRequest(draft) }),
    dismissSaveSuccess: () => setSaveSuccessVisible(false),
    retry: () => void refetch(),
    changePage: (nextPage: number) => void navigate({ search: (prev) => ({ ...prev, page: nextPage }) }),
    changePageSize: (nextPageSize: number) =>
      void navigate({ search: (prev) => ({ ...prev, page: 1, pageSize: nextPageSize }) }),
  }
}
