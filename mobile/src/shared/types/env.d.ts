// Expo types unknown process.env keys as `any` – declare every variable the app reads (see .env.example).
declare namespace NodeJS {
  interface ProcessEnv {
    // Inlined into the bundle by Metro (EXPO_PUBLIC_ prefix).
    EXPO_PUBLIC_FIXTURES_API_URL?: string
    EXPO_PUBLIC_LOCATION_API_URL?: string
  }
}
