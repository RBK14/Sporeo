import { useEffect, useState } from 'react'
import { getRouteApi } from '@tanstack/react-router'
import { keepPreviousData } from '@tanstack/react-query'

import { getProblemKind } from '@/shared/api/problemKind'

import {
  useCancelFixture,
  useDeleteFixture,
  useGetAdminFixtures,
  useUnlockFixtureForSync,
} from '../api/generated/fixturesApi'
import { type FixtureCommand, type FixtureDialog } from './fixtures.types'
import { type FixturesFilters, hasActiveFilters } from './fixturesSearch'
import { mapFixtures } from './mapFixtures'
import { toFixturesParams } from './toFixturesParams'
import { useFixtureFilterOptions } from './useFixtureFilterOptions'
import { useInvalidateFixtureQueries } from './useInvalidateFixtureQueries'
import { useVenueOptions } from './useVenueOptions'

const fixturesRoute = getRouteApi('/fixtures')

// Confirmation shown in a snackbar after a successful change.
export type FixtureFeedback = 'edit' | FixtureCommand

// ViewModel of the fixtures page. Owns:
//  - server state via React Query (every change is a single mutation followed by invalidation – no draft),
//  - paging and filters via URL search params,
//  - the dialog opened for a row and the last success message in local state.
// The edit form has its own ViewModel (useFixtureEditViewModel), mounted only while the dialog is open.
export const useFixturesViewModel = () => {
  const navigate = fixturesRoute.useNavigate()
  const search = fixturesRoute.useSearch()
  const invalidateFixture = useInvalidateFixtureQueries()

  const [dialog, setDialog] = useState<FixtureDialog | null>(null)
  const [feedback, setFeedback] = useState<FixtureFeedback | null>(null)
  // Kept apart from the message, so the snackbar does not lose its text while it fades out.
  const [isFeedbackVisible, setFeedbackVisible] = useState(false)
  const [venueFilterInput, setVenueFilterInput] = useState('')

  const filterOptions = useFixtureFilterOptions(search)
  const venueFilterOptions = useVenueOptions(venueFilterInput)

  const { data, isLoading, isError, isFetching, isPlaceholderData, refetch } = useGetAdminFixtures(
    toFixturesParams(search),
    { query: { select: mapFixtures, placeholderData: keepPreviousData } },
  )

  const commandOptions = (command: FixtureCommand) => ({
    mutation: {
      onSuccess: async (_: void, { fixtureId }: { fixtureId: string }) => {
        // Stays pending until the list is reloaded, so the row never shows its old state after the dialog closes.
        await invalidateFixture(fixtureId)
        setDialog(null)
        setFeedback(command)
        setFeedbackVisible(true)
      },
      onError: (error: Parameters<typeof getProblemKind>[0], { fixtureId }: { fixtureId: string }) => {
        // The fixture was changed or removed meanwhile – reload it, so the row shows why the command failed.
        const kind = getProblemKind(error)
        if (kind === 'conflict' || kind === 'notFound') {
          void invalidateFixture(fixtureId)
        }
      },
    },
  })

  const commands = {
    cancel: useCancelFixture(commandOptions('cancel')),
    unlock: useUnlockFixtureForSync(commandOptions('unlock')),
    delete: useDeleteFixture(commandOptions('delete')),
  } satisfies Record<FixtureCommand, unknown>

  const activeCommand = dialog && dialog.kind !== 'edit' ? commands[dialog.kind] : undefined
  const lastPage = data ? Math.max(1, Math.ceil(data.totalCount / search.pageSize)) : undefined

  // A page beyond the end (stale link, narrower filters) is replaced with the last existing one.
  useEffect(() => {
    if (lastPage !== undefined && !isPlaceholderData && search.page > lastPage) {
      void navigate({ search: (prev) => ({ ...prev, page: lastPage }), replace: true })
    }
  }, [lastPage, isPlaceholderData, search.page, navigate])

  // Any filter change starts again from the first page.
  const changeFilters = (patch: Partial<FixturesFilters>) =>
    void navigate({ search: (prev) => ({ ...prev, ...patch, page: 1 }) })

  return {
    fixtures: data,
    isLoading,
    // The requested page cannot be shown (previous page data is only a placeholder while the next page loads).
    isLoadError: isError && (!data || isPlaceholderData),
    // A background refetch (e.g. after a change) failed – the loaded data stays visible but may be outdated.
    isStale: isError && !!data && !isPlaceholderData,
    isFetching,

    search,
    hasActiveFilters: hasActiveFilters(search),
    ...filterOptions,
    venueOptions: venueFilterOptions.venueOptions,
    isVenuesLoading: venueFilterOptions.isLoading,
    changeVenueInput: setVenueFilterInput,
    changeFilters,
    // Leagues and seasons belong to the selected parent, so they are cleared with it.
    changeSport: (sportId?: string) => changeFilters({ sportId, leagueId: undefined, seasonId: undefined }),
    changeLeague: (leagueId?: string) => changeFilters({ leagueId, seasonId: undefined }),
    clearFilters: () => void navigate({ search: ({ pageSize }) => ({ page: 1, pageSize }) }),
    changePage: (page: number) => void navigate({ search: (prev) => ({ ...prev, page }) }),
    changePageSize: (pageSize: number) => void navigate({ search: (prev) => ({ ...prev, page: 1, pageSize }) }),
    retry: () => void refetch(),

    dialog,
    isCommandPending: activeCommand?.isPending ?? false,
    commandError: activeCommand?.error ? getProblemKind(activeCommand.error) : undefined,
    openDialog: (next: FixtureDialog) => {
      // An error belongs to the dialog it happened in.
      Object.values(commands).forEach((command) => command.reset())
      setDialog(next)
    },
    closeDialog: () => {
      if (!activeCommand?.isPending) {
        setDialog(null)
      }
    },
    confirmCommand: () => {
      if (dialog && dialog.kind !== 'edit') {
        commands[dialog.kind].mutate({ fixtureId: dialog.fixture.id })
      }
    },
    // Called by the edit dialog after its own save; the queries are already invalidated.
    completeEdit: () => {
      setDialog(null)
      setFeedback('edit')
      setFeedbackVisible(true)
    },

    feedback,
    isFeedbackVisible,
    dismissFeedback: () => setFeedbackVisible(false),
  }
}
