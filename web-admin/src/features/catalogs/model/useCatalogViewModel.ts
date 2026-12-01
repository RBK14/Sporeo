// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useEffect, useReducer, useRef } from 'react'
import { useTranslation } from 'react-i18next'
import { getRouteApi, useBlocker } from '@tanstack/react-router'
import { keepPreviousData, useQueryClient } from '@tanstack/react-query'

import { getGetAdminDashboardQueryKey } from '@/features/dashboard/api/generated/dashboardApi'
import { type ApiError, retryTransientFailures, SNACKBAR_ERRORS } from '@/shared/api/apiError'
import { FixturesErrorCode } from '@/shared/api/generated/models'
import { notify } from '@/shared/notifications/notificationStore'

import {
  getGetCatalogQueryKey,
  useGetCatalog,
  useRefreshCatalog,
  useUpdateMonitoring,
} from '../api/generated/catalogsApi'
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

// The worker caches the provider catalog and refreshes it periodically; the API only reads that cache, so the catalog
// rarely changes within a minute.
const CATALOG_STALE_TIME_MS = 60_000

// The refresh is only requested – the worker loads the catalog in the background, so it is reloaded once a bit later.
const CATALOG_RELOAD_DELAY_MS = 5_000

// The worker has not cached the catalog yet (e.g. right after the first start).
const isCatalogUnavailable = (error: ApiError) => error.code === FixturesErrorCode.CatalogUnavailable

// Loading the catalog takes the worker up to a minute, so retrying right away would not help; the page offers a retry.
const retryCatalog = (failureCount: number, error: ApiError) =>
  !isCatalogUnavailable(error) && retryTransientFailures(failureCount, error)

const catalogRoute = getRouteApi('/_app/catalog')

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
  const reloadTimeoutRef = useRef<ReturnType<typeof setTimeout>>(undefined)

  const { data, error, isLoading, isError, isFetching, isPlaceholderData, refetch } = useGetCatalog(
    { PageNumber: page, PageSize: pageSize },
    {
      query: {
        select: mapCatalog,
        placeholderData: keepPreviousData,
        staleTime: CATALOG_STALE_TIME_MS,
        retry: retryCatalog,
      },
    },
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
        notify.success('catalog.saved')
      },
      onError: (error) => {
        // A conflict means the catalog changed meanwhile – reload it so `sync` updates the draft's ids and statuses.
        // An unavailable catalog is reloaded too, so the page shows that instead of the outdated data.
        if (error.kind === 'conflict' || isCatalogUnavailable(error)) {
          void queryClient.invalidateQueries({ queryKey: getGetCatalogQueryKey() })
        }
      },
    },
  })

  const refreshCatalog = useRefreshCatalog({
    mutation: {
      // The page has no place for this error, so it goes to the snackbar.
      meta: SNACKBAR_ERRORS,
      onSuccess: () => {
        notify.success('catalog.refreshRequested')
        // The draft stays: the reload only refreshes its snapshots (`sync`).
        clearTimeout(reloadTimeoutRef.current)
        reloadTimeoutRef.current = setTimeout(
          () => void queryClient.invalidateQueries({ queryKey: getGetCatalogQueryKey() }),
          CATALOG_RELOAD_DELAY_MS,
        )
      },
    },
  })

  useEffect(() => () => clearTimeout(reloadTimeoutRef.current), [])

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

  // The requested page cannot be shown (previous page data is only a placeholder while the next page loads).
  const cannotShowPage = isError && (!data || isPlaceholderData)
  const isUnavailable = cannotShowPage && !!error && isCatalogUnavailable(error)

  return {
    catalog: data,
    isLoading,
    isLoadError: cannotShowPage && !isUnavailable,
    // The worker has not loaded the catalog yet – an expected state, not a failure.
    isCatalogUnavailable: isUnavailable,
    loadError: error ?? undefined,
    // A background refetch (e.g. after a save) failed – the loaded data stays visible but may be outdated.
    isStale: isError && !!data && !isPlaceholderData,
    isFetching,
    page,
    pageSize,

    changesCount,
    isSaving: updateMonitoring.isPending,
    saveError: updateMonitoring.error ?? undefined,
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
    retry: () => void refetch(),
    isRefreshing: refreshCatalog.isPending,
    refreshCatalog: () => refreshCatalog.mutate(),
    changePage: (nextPage: number) => void navigate({ search: (prev) => ({ ...prev, page: nextPage }) }),
    changePageSize: (nextPageSize: number) =>
      void navigate({ search: (prev) => ({ ...prev, page: 1, pageSize: nextPageSize }) }),
  }
}
