// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type Href, router } from 'expo-router'

// Built as unknown: the generated typed routes do not reliably list the app routes.
const HOME_HREF: unknown = '/'

// Back to the previous screen; a screen opened from a deep link has none, so it goes home instead.
export const goBack = () => {
  if (router.canGoBack()) {
    router.back()
  } else {
    router.replace(HOME_HREF as Href)
  }
}
