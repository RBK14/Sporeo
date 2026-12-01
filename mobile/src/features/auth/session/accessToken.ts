// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

export interface SessionUser {
  id: string
  email: string
}

interface AccessTokenClaims {
  sub?: unknown
  email?: unknown
}

// Base64url to text. The bytes are UTF-8, so they are turned into %XX escapes for decodeURIComponent instead of relying
// on TextDecoder, which Hermes does not provide everywhere.
const decodeBase64Url = (value: string): string => {
  const base64 = value
    .replaceAll('-', '+')
    .replaceAll('_', '/')
    .padEnd(Math.ceil(value.length / 4) * 4, '=')
  const escaped = Array.from(atob(base64), (char) => `%${char.charCodeAt(0).toString(16).padStart(2, '0')}`).join('')
  return decodeURIComponent(escaped)
}

// Reads the user from the payload of the access token, for the UI only: the signature is not checked here, the gateway
// and the services validate the token on every request. Null for a malformed token.
export const readAccessToken = (accessToken: string): SessionUser | null => {
  const payload = accessToken.split('.')[1]

  if (!payload) {
    return null
  }

  try {
    const { sub, email } = JSON.parse(decodeBase64Url(payload)) as AccessTokenClaims

    if (typeof sub !== 'string' || typeof email !== 'string') {
      return null
    }

    return { id: sub, email }
  } catch {
    return null
  }
}
