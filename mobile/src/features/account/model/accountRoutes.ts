// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type Href } from 'expo-router'

// Built as unknown: the generated typed routes do not reliably list the app routes.
const PROFILE: unknown = '/profile'
const DELETE_ACCOUNT: unknown = '/account/delete'

export const accountHrefs = {
  // Public: a guest sees the invitation to sign in there.
  profile: PROFILE as Href,
  // Signed in only (see the root layout).
  deleteAccount: DELETE_ACCOUNT as Href,
}
