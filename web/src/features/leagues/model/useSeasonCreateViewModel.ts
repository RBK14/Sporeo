import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'

import { useCreateSeason } from '@/features/seasons/api/generated/seasonsApi'
import { getProblemKind } from '@/shared/api/problemKind'

import { type SeasonFormValues, seasonFormSchema } from './seasonForm'
import { useSeasonMutationCallbacks } from './useLeagueMutationCallbacks'

// ViewModel of the add season dialog of a league. Lives only while the dialog is open, so every opening starts empty.
export const useSeasonCreateViewModel = (leagueId: string, onCreated: () => void) => {
  const mutationCallbacks = useSeasonMutationCallbacks(leagueId)

  const form = useForm<SeasonFormValues>({
    resolver: zodResolver(seasonFormSchema),
    defaultValues: { name: '' },
  })

  const creation = useCreateSeason({ mutation: mutationCallbacks(onCreated) })

  return {
    form,
    isSaving: creation.isPending,
    saveError: creation.error ? getProblemKind(creation.error) : undefined,
    save: form.handleSubmit(({ name }) => creation.mutate({ data: { leagueId, name } })),
  }
}
