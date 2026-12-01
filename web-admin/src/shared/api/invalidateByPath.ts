// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type QueryClient } from '@tanstack/react-query'

// Generated query keys start with the request path: a list is [path, params?], a record is [`${path}/${id}`].
// Invalidates both – the list with any params and every record under the path.
export const invalidateByPath = (queryClient: QueryClient, path: string) =>
  queryClient.invalidateQueries({
    predicate: ({ queryKey: [key] }) => typeof key === 'string' && (key === path || key.startsWith(`${path}/`)),
  })
