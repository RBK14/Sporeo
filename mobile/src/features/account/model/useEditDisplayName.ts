// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { zodResolver } from '@hookform/resolvers/zod'
import { useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { Keyboard } from 'react-native'

import { getGetUserProfileQueryKey, useUpdateUserProfile } from '@/features/auth/api/generated/authApi'
import { applyFieldErrors, getFormError } from '@/shared/api/formErrors'

import { type DisplayNameFormValues, displayNameFormSchema } from './accountForms'

// The dialog that changes the display name. The answer is the changed profile, so the cache takes it without a reload.
export const useEditDisplayName = () => {
  const queryClient = useQueryClient()
  const [isOpen, setIsOpen] = useState(false)
  const form = useForm<DisplayNameFormValues>({
    resolver: zodResolver(displayNameFormSchema),
    defaultValues: { displayName: '' },
    mode: 'onTouched',
  })

  const mutation = useUpdateUserProfile({
    mutation: {
      onSuccess: (profile) => {
        queryClient.setQueryData(getGetUserProfileQueryKey(), profile)
        setIsOpen(false)
      },
      onError: (error) => applyFieldErrors(form, error),
    },
  })

  return {
    isOpen,
    form,
    isSaving: mutation.isPending,
    // What the field does not show of a refused change.
    failure: getFormError(form, mutation.error),
    open: (displayName: string) => {
      form.reset({ displayName })
      mutation.reset()
      setIsOpen(true)
    },
    close: () => setIsOpen(false),
    // Once per change: the keyboard's "done" stays live while the change is saved.
    save: form.handleSubmit((values) => {
      if (mutation.isPending) {
        return
      }

      Keyboard.dismiss()
      mutation.mutate({ data: values })
    }),
  }
}
