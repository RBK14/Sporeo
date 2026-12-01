// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useEffect, useState } from 'react'
import { z } from 'zod'

// The query of the links Identity e-mails (password reset, e-mail confirmation): ?userId=…&token=…
// A broken value is dropped instead of failing the route, so the page can explain that the link is invalid.
export const emailLinkSearchSchema = z.object({
  userId: z.guid().optional().catch(undefined),
  token: z.string().min(1).optional().catch(undefined),
})

export type EmailLinkSearch = z.infer<typeof emailLinkSearchSchema>

export interface EmailLink {
  userId: string
  token: string
}

// Keeps the link in the ViewModel and removes it from the address bar, so the one-time token is not left in the
// history or shown on screen. Null for an incomplete link.
export const useEmailLink = (search: EmailLinkSearch, clearSearch: () => void): EmailLink | null => {
  const [link] = useState(() =>
    search.userId && search.token ? { userId: search.userId, token: search.token } : null,
  )
  const hasSearch = search.userId !== undefined || search.token !== undefined

  useEffect(() => {
    if (hasSearch) {
      clearSearch()
    }
  }, [hasSearch, clearSearch])

  return link
}
