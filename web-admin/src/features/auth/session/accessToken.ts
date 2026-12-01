// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

// The role that opens the panel. The token server grants it only to the panel's client.
export const ADMIN_ROLE = 'Admin'

export interface SessionUser {
  id: string
  email: string
  roles: string[]
}

interface AccessTokenClaims {
  sub?: unknown
  email?: unknown
  // One role is a string, several are an array.
  role?: unknown
}

const decodeBase64Url = (value: string): string => {
  const base64 = value.replaceAll('-', '+').replaceAll('_', '/').padEnd(Math.ceil(value.length / 4) * 4, '=')
  const bytes = Uint8Array.from(atob(base64), (char) => char.charCodeAt(0))
  return new TextDecoder().decode(bytes)
}

const toRoles = (role: unknown): string[] => {
  if (typeof role === 'string') {
    return [role]
  }

  return Array.isArray(role) ? role.filter((item): item is string => typeof item === 'string') : []
}

// Reads the user from the payload of the access token, for the UI only: the signature is not checked here, the gateway
// and the services validate the token on every request. Null for a malformed token.
export const readAccessToken = (accessToken: string): SessionUser | null => {
  const payload = accessToken.split('.')[1]

  if (!payload) {
    return null
  }

  try {
    const { sub, email, role } = JSON.parse(decodeBase64Url(payload)) as AccessTokenClaims

    if (typeof sub !== 'string' || typeof email !== 'string') {
      return null
    }

    return { id: sub, email, roles: toRoles(role) }
  } catch {
    return null
  }
}
