// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

// Addresses and the administrator of the end-to-end environment (backend/src/Platform/Sporeo.E2E.AppHost).
// The defaults match its fixed ports and appsettings.json; each can be overridden by an environment variable.
export const e2eEnv = {
  webUrl: process.env.E2E_WEB_URL ?? 'http://localhost:5183',
  apiUrl: process.env.E2E_API_URL ?? 'http://localhost:5126',
  mailPitUrl: process.env.E2E_MAILPIT_URL ?? 'http://localhost:5191',
  admin: {
    email: process.env.E2E_ADMIN_EMAIL ?? 'admin@sporeo.local',
    password: process.env.E2E_ADMIN_PASSWORD ?? 'e2e-Admin-P@ssw0rd',
  },
} as const

export interface Credentials {
  email: string
  password: string
}
