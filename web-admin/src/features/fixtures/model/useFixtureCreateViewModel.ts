// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useState } from 'react'
import { useForm, useWatch } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'

import { getFormError, showFieldErrors } from '@/shared/api/formErrors'

import { useCreateFixture } from '../api/generated/fixturesApi'
import {
  emptyFixtureCreateValues,
  type FixtureCreateValues,
  fixtureCreateSchema,
  toCreateFixtureRequest,
} from './fixtureCreateForm'
import { useFixtureFilterOptions } from './useFixtureFilterOptions'
import { useInvalidateFixtureQueries } from './useInvalidateFixtureQueries'
import { useVenueOptions } from './useVenueOptions'

// The venue is picked as an option, but sent as its id.
const FIELD_RENAMES = { venueId: 'venue' } as const

// ViewModel of the create fixture dialog. Lives only while the dialog is open, so every opening starts empty.
// The created fixture has no provider, so synchronization never changes it.
export const useFixtureCreateViewModel = (onCreated: () => void) => {
  const invalidateFixtures = useInvalidateFixtureQueries()
  const [venueInput, setVenueInput] = useState('')
  // Never reset, so reopening the picker shows the cached options right away.
  const [isVenuePickerOpen, setVenuePickerOpen] = useState(false)

  const form = useForm<FixtureCreateValues>({
    resolver: zodResolver(fixtureCreateSchema),
    defaultValues: emptyFixtureCreateValues,
  })
  const [sportId, leagueId] = useWatch({ control: form.control, name: ['sportId', 'leagueId'] })

  // Deleted seasons are not offered – the API rejects them.
  const { sports, leagues, seasons } = useFixtureFilterOptions({
    sportId: sportId || undefined,
    leagueId: leagueId || undefined,
  })
  const { venueOptions, isLoading: isVenuesLoading } = useVenueOptions(venueInput, isVenuePickerOpen)

  const create = useCreateFixture({
    mutation: {
      onSuccess: async () => {
        await invalidateFixtures()
        onCreated()
      },
    },
  })

  return {
    form,
    sports,
    leagues,
    seasons,
    isLeagueEnabled: sportId !== '',
    isSeasonEnabled: leagueId !== '',
    isSaving: create.isPending,
    saveError: getFormError(form, create.error, FIELD_RENAMES),
    venueOptions,
    isVenuesLoading,
    changeVenueInput: setVenueInput,
    openVenuePicker: () => setVenuePickerOpen(true),
    // Leagues and seasons belong to the selected parent, so they are cleared with it.
    changeSport: (value: string) => {
      form.setValue('sportId', value, { shouldValidate: form.formState.isSubmitted })
      form.setValue('leagueId', '')
      form.setValue('seasonId', '')
    },
    changeLeague: (value: string) => {
      form.setValue('leagueId', value)
      form.setValue('seasonId', '')
    },
    save: form.handleSubmit((values) =>
      create.mutate({ data: toCreateFixtureRequest(values) }, showFieldErrors(form, FIELD_RENAMES)),
    ),
  }
}
