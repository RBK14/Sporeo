// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { Stack } from 'expo-router'

// The sign-in, sign-up and password reset screens, presented together as one modal (see the root layout). Every
// screen renders its own AuthScreenLayout.
export default function AuthLayout() {
  return <Stack screenOptions={{ headerShown: false }} />
}
