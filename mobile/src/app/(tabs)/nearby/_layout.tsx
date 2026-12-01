// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { Stack } from 'expo-router'

// Map (index) and list share the filters through route params. Switching views replaces the
// screen without animation; each screen renders the shared FixturesHeader itself.
export default function MapTabLayout() {
  return <Stack screenOptions={{ headerShown: false, animation: 'none' }} />
}
