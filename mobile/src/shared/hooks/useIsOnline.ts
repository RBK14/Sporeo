// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useNetworkState } from 'expo-network'

// Whether the device has a connection. Unknown (undefined) counts as online – requests fail on their own when it is
// not. The same source feeds React Query's onlineManager (see queryClient.ts), which pauses queries while offline.
export const useIsOnline = (): boolean => useNetworkState().isConnected !== false
