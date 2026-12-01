// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useMemo } from 'react'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'

import { getFormError, showFieldErrors } from '@/shared/api/formErrors'

import { useGetAdminVenueDetails, useUpdateVenueCoordinates } from '../api/generated/venuesApi'
import {
  emptyLocationValues,
  toUpdateVenueCoordinatesRequest,
  toVenueLocationValues,
  venueLocationSchema,
  type VenueLocationValues,
} from './venueForm'
import { useVenueMutationCallbacks } from './useVenueMutationCallbacks'

// ViewModel of the location dialog: sets the address and coordinates of a venue (e.g. when geocoding found nothing).
// The list item lacks the street, so the form is filled from the venue details. Lives only while the dialog is open,
// so every opening starts from fresh server data.
export const useVenueLocationViewModel = (venueId: string, onSaved: () => void) => {
  const mutationCallbacks = useVenueMutationCallbacks()

  const details = useGetAdminVenueDetails(venueId)

  const values = useMemo(() => details.data && toVenueLocationValues(details.data), [details.data])
  const form = useForm<VenueLocationValues>({
    resolver: zodResolver(venueLocationSchema),
    defaultValues: emptyLocationValues,
    // Filled from the loaded venue; a background refetch keeps what the user has already changed.
    values,
    resetOptions: { keepDirtyValues: true },
  })

  const update = useUpdateVenueCoordinates({ mutation: mutationCallbacks(onSaved) })

  return {
    form,
    isLoading: details.isLoading,
    isLoadError: details.isError && !details.data,
    isSaving: update.isPending,
    saveError: getFormError(form, update.error),
    save: form.handleSubmit((values) =>
      update.mutate({ venueId, data: toUpdateVenueCoordinatesRequest(values) }, showFieldErrors(form)),
    ),
  }
}
