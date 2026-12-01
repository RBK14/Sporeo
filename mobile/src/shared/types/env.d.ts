// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

// Expo types unknown process.env keys as `any` – declare every variable the app reads (see .env.example).
declare namespace NodeJS {
  interface ProcessEnv {
    // Inlined into the bundle by Metro (EXPO_PUBLIC_ prefix).
    EXPO_PUBLIC_API_URL?: string
  }
}
