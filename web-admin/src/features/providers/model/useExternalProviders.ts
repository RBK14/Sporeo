// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { SNACKBAR_ERRORS } from '@/shared/api/apiError'

import { useGetExternalProviders } from '../api/generated/providersApi'

// Providers records can be synchronized from. The list changes only with a deployment, so it is loaded once.
export const useExternalProviders = () =>
  useGetExternalProviders({ query: { staleTime: Infinity, meta: SNACKBAR_ERRORS } })
