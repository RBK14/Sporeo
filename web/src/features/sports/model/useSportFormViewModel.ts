import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { useMutation } from '@tanstack/react-query'
import { type AxiosError } from 'axios'

import { getProblemKind } from '@/shared/api/problemKind'

import { createSport, updateSport } from '../api/generated/sportsApi'
import { type SportFormValues, sportFormSchema } from './sportForm'
import { type Sport } from './sports.types'
import { useSportMutationCallbacks } from './useSportMutationCallbacks'

// What is saved: the name, and the sport when renaming (none when creating).
interface SportSave {
  sportId?: string
  name: string
}

// ViewModel of the create and rename dialogs – without a sport it creates one, with a sport it renames it. Lives only
// while the dialog is open, so every opening starts from the current name (the list item has everything needed).
export const useSportFormViewModel = (sport: Sport | undefined, onSaved: () => void) => {
  const mutationCallbacks = useSportMutationCallbacks()

  const form = useForm<SportFormValues>({
    resolver: zodResolver(sportFormSchema),
    defaultValues: { name: sport?.name ?? '' },
  })

  // One mutation for both modes; the generated request functions are picked by the presence of the sport.
  const mutation = useMutation<unknown, AxiosError, SportSave>({
    mutationFn: ({ sportId, name }) => (sportId ? updateSport(sportId, { name }) : createSport({ name })),
    ...mutationCallbacks(onSaved),
  })

  return {
    form,
    isEdit: sport !== undefined,
    isSaving: mutation.isPending,
    saveError: mutation.error ? getProblemKind(mutation.error) : undefined,
    save: form.handleSubmit(({ name }) => mutation.mutate({ sportId: sport?.id, name })),
  }
}
