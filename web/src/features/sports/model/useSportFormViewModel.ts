import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'

import { getProblemKind } from '@/shared/api/problemKind'

import { useCreateSport, useUpdateSport } from '../api/generated/sportsApi'
import { type SportFormValues, sportFormSchema } from './sportForm'
import { type Sport } from './sports.types'
import { useSportMutationCallbacks } from './useSportMutationCallbacks'

// ViewModel of the create and rename dialogs – without a sport it creates one, with a sport it renames it. Lives only
// while the dialog is open, so every opening starts from the current name (the list item has everything needed).
export const useSportFormViewModel = (sport: Sport | undefined, onSaved: () => void) => {
  const mutationCallbacks = useSportMutationCallbacks()

  const form = useForm<SportFormValues>({
    resolver: zodResolver(sportFormSchema),
    defaultValues: { name: sport?.name ?? '' },
  })

  const create = useCreateSport({ mutation: mutationCallbacks(onSaved) })
  const update = useUpdateSport({ mutation: mutationCallbacks(onSaved) })
  const mutation = sport ? update : create

  return {
    form,
    isEdit: sport !== undefined,
    isSaving: mutation.isPending,
    saveError: mutation.error ? getProblemKind(mutation.error) : undefined,
    save: form.handleSubmit(({ name }) => {
      if (sport) {
        update.mutate({ sportId: sport.id, data: { name } })
      } else {
        create.mutate({ data: { name } })
      }
    }),
  }
}
