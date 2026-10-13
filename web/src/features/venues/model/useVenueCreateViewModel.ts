import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'

import { getProblemKind } from '@/shared/api/problemKind'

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
    saveError: create.error ? getProblemKind(create.error) : undefined,
    save: form.handleSubmit((values) => create.mutate({ data: toCreateVenueRequest(values) })),
  }
}
