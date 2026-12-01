// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'

import { useCreateSeason } from '@/features/seasons/api/generated/seasonsApi'

import { getFormError, showFieldErrors } from '@/shared/api/formErrors'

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
    saveError: getFormError(form, creation.error),
    save: form.handleSubmit(({ name }) => creation.mutate({ data: { leagueId, name } }, showFieldErrors(form))),
  }
}
