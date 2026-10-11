import { useMemo, useState } from 'react'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'

import { getProblemKind } from '@/shared/api/problemKind'

import { useGetAdminFixtureDetails, useUpdateFixtureMetadata } from '../api/generated/fixturesApi'
import {
  type FixtureEditValues,
  fixtureEditSchema,
  toFixtureEditValues,
  toUpdateFixtureMetadataRequest,
} from './fixtureEditForm'
import { useInvalidateFixtureQueries } from './useInvalidateFixtureQueries'
import { useVenueOptions } from './useVenueOptions'

const emptyValues: FixtureEditValues = { name: '', startDate: '', venue: null }

// ViewModel of the fixture edit dialog. The list item lacks the venue id, so the form is filled from the fixture
// details. Lives only while the dialog is open, so every opening starts from fresh server data.
export const useFixtureEditViewModel = (fixtureId: string, onSaved: () => void) => {
  const invalidateFixture = useInvalidateFixtureQueries()
  const [venueInput, setVenueInput] = useState('')
  // Never reset, so reopening the picker shows the cached options right away.
  const [isVenuePickerOpen, setVenuePickerOpen] = useState(false)

  const details = useGetAdminFixtureDetails(fixtureId)
  const { venueOptions, isLoading: isVenuesLoading } = useVenueOptions(venueInput, isVenuePickerOpen)

  const values = useMemo(() => details.data && toFixtureEditValues(details.data), [details.data])
  const form = useForm<FixtureEditValues>({
    resolver: zodResolver(fixtureEditSchema),
    defaultValues: emptyValues,
    // Filled from the loaded fixture; a background refetch keeps what the user has already changed.
    values,
    resetOptions: { keepDirtyValues: true },
  })

  const update = useUpdateFixtureMetadata({
    mutation: {
      onSuccess: async (_, { fixtureId: id }) => {
        await invalidateFixture(id)
        onSaved()
      },
      onError: (error, { fixtureId: id }) => {
        const kind = getProblemKind(error)
        if (kind === 'conflict' || kind === 'notFound') {
          void invalidateFixture(id)
        }
      },
    },
  })

  return {
    form,
    fixture: details.data,
    isLoading: details.isLoading,
    isLoadError: details.isError && !details.data,
    isSaving: update.isPending,
    saveError: update.error ? getProblemKind(update.error) : undefined,
    venueOptions,
    isVenuesLoading,
    changeVenueInput: setVenueInput,
    openVenuePicker: () => setVenuePickerOpen(true),
    save: form.handleSubmit((values) => {
      if (details.data) {
        update.mutate({ fixtureId, data: toUpdateFixtureMetadataRequest(values, details.data) })
      }
    }),
  }
}
