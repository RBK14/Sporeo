// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'

import { getFormError, showFieldErrors } from '@/shared/api/formErrors'

import { useUpdateVenueMetadata } from '../api/generated/venuesApi'
import { toUpdateVenueMetadataRequest, venueEditSchema, type VenueEditValues } from './venueForm'
import { type VenueDialogTarget } from './venues.types'
import { useVenueMutationCallbacks } from './useVenueMutationCallbacks'

// ViewModel of the edit dialog: corrects the name of a venue (the location has its own dialog). Lives only while the
// dialog is open, so every opening starts from the current data (the list item has everything needed).
export const useVenueEditViewModel = (venue: VenueDialogTarget, onSaved: () => void) => {
  const mutationCallbacks = useVenueMutationCallbacks()

  const form = useForm<VenueEditValues>({
    resolver: zodResolver(venueEditSchema),
    defaultValues: { name: venue.name },
  })

  const update = useUpdateVenueMetadata({ mutation: mutationCallbacks(onSaved) })

  return {
    form,
    isSaving: update.isPending,
    saveError: getFormError(form, update.error),
    save: form.handleSubmit((values) =>
      update.mutate({ venueId: venue.id, data: toUpdateVenueMetadataRequest(values) }, showFieldErrors(form)),
    ),
  }
}
