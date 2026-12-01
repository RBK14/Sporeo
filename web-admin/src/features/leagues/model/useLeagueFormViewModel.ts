// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { useMutation } from '@tanstack/react-query'

import { type ApiError } from '@/shared/api/apiError'
import { getFormError, showFieldErrors } from '@/shared/api/formErrors'

import { createLeague, updateLeagueMetadata } from '../api/generated/leaguesApi'
import {
  leagueCreateSchema,
  leagueFormSchema,
  type LeagueFormValues,
  toCreateLeagueRequest,
  toUpdateLeagueMetadataRequest,
} from './leagueForm'
import { type LeagueDialogTarget } from './leagues.types'
import { useLeagueMutationCallbacks } from './useLeagueMutationCallbacks'
import { useSportOptions } from './useSportOptions'

// What is saved: the form, and the league when editing (none when creating).
interface LeagueSave {
  leagueId?: string
  values: LeagueFormValues
}

// ViewModel of the create and edit dialogs – without a league it creates one, with a league it corrects its name and
// country (the sport cannot change). Lives only while the dialog is open, so every opening starts from the current
// data (the list item has everything needed).
export const useLeagueFormViewModel = (league: LeagueDialogTarget | undefined, onSaved: () => void) => {
  const mutationCallbacks = useLeagueMutationCallbacks()
  const isEdit = league !== undefined
  // Only a new league gets its sport chosen.
  const sportOptions = useSportOptions({ isEnabled: !isEdit })

  const form = useForm<LeagueFormValues>({
    resolver: zodResolver(isEdit ? leagueFormSchema : leagueCreateSchema),
    defaultValues: { sportId: '', name: league?.name ?? '', country: league?.country ?? '' },
  })

  // One mutation for both modes; the generated request functions are picked by the presence of the league.
  const mutation = useMutation<unknown, ApiError, LeagueSave>({
    mutationFn: ({ leagueId, values }) =>
      leagueId
        ? updateLeagueMetadata(leagueId, toUpdateLeagueMetadataRequest(values))
        : createLeague(toCreateLeagueRequest(values)),
    ...mutationCallbacks(onSaved),
  })

  return {
    form,
    isEdit,
    sportOptions,
    isSaving: mutation.isPending,
    saveError: getFormError(form, mutation.error),
    save: form.handleSubmit((values) =>
      mutation.mutate({ leagueId: league?.id, values }, showFieldErrors(form)),
    ),
  }
}
