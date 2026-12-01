// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'

import { getFormError, showFieldErrors } from '@/shared/api/formErrors'

import { useCreateVenue } from '../api/generated/venuesApi'
import { emptyLocationValues, toCreateVenueRequest, venueCreateSchema, type VenueCreateValues } from './venueForm'
import { useVenueMutationCallbacks } from './useVenueMutationCallbacks'

// ViewModel of the create dialog: a manually created venue with an optional address and coordinates. A venue saved
// without coordinates is geocoded by the API in the background. Lives only while the dialog is open.
export const useVenueCreateViewModel = (onSaved: () => void) => {
  const mutationCallbacks = useVenueMutationCallbacks()

  const form = useForm<VenueCreateValues>({
    resolver: zodResolver(venueCreateSchema),
    defaultValues: { name: '', ...emptyLocationValues },
  })

  const create = useCreateVenue({ mutation: mutationCallbacks(onSaved) })

  return {
    form,
    isSaving: create.isPending,
    saveError: getFormError(form, create.error),
    save: form.handleSubmit((values) => create.mutate({ data: toCreateVenueRequest(values) }, showFieldErrors(form))),
  }
}
