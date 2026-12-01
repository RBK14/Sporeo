// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useExternalProviders } from './useExternalProviders'

// Provider filter of the admin lists. The URL keeps any value, but only the key of a supported provider is sent –
// an old link (e.g. a name typed into the former text field) would otherwise be rejected by the API. While a
// selected provider is being checked the list waits (`isReady`), so it is not loaded once without the filter first.
export const useProviderFilter = (selectedKey: string | undefined) => {
  const { data: providers, isError } = useExternalProviders()
  const isKnown = !!providers?.some((provider) => provider.key === selectedKey)

  return {
    providers: providers ?? [],
    // Sent as is when the providers could not be loaded – the API then reports an unknown one.
    providerKey: isKnown || isError ? selectedKey : undefined,
    isReady: selectedKey === undefined || providers !== undefined || isError,
    // The selected provider is not supported; the ViewModel drops it from the URL.
    isSelectedUnknown: selectedKey !== undefined && providers !== undefined && !isKnown,
  }
}
