// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useMemo, useState } from 'react'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'

import { getFormError, showFieldErrors } from '@/shared/api/formErrors'

import { useGetAdminFixtureDetails, useUpdateFixtureMetadata } from '../api/generated/fixturesApi'
import {
  type FixtureEditValues,
  fixtureEditSchema,
  toFixtureEditValues,
  toUpdateFixtureMetadataRequest,
} from './fixtureEditForm'
import { useFixtureMutationCallbacks } from './useFixtureMutationCallbacks'
import { useVenueOptions } from './useVenueOptions'

// The venue is picked as an option, but sent as its id.
const FIELD_RENAMES = { venueId: 'venue' } as const

const emptyValues: FixtureEditValues = { name: '', startDate: '', venue: null }

// ViewModel of the fixture edit dialog. The list item lacks the venue id, so the form is filled from the fixture
// details. Lives only while the dialog is open, so every opening starts from fresh server data.
export const useFixtureEditViewModel = (fixtureId: string, onSaved: () => void) => {
  const mutationCallbacks = useFixtureMutationCallbacks()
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

  const update = useUpdateFixtureMetadata({ mutation: mutationCallbacks(onSaved) })

  return {
    form,
    fixture: details.data,
    isLoading: details.isLoading,
    isLoadError: details.isError && !details.data,
    isSaving: update.isPending,
    saveError: getFormError(form, update.error, FIELD_RENAMES),
    venueOptions,
    isVenuesLoading,
    changeVenueInput: setVenueInput,
    openVenuePicker: () => setVenuePickerOpen(true),
    save: form.handleSubmit((values) => {
      if (details.data) {
        update.mutate(
          { fixtureId, data: toUpdateFixtureMetadataRequest(values, details.data) },
          showFieldErrors(form, FIELD_RENAMES),
        )
      }
    }),
  }
}
