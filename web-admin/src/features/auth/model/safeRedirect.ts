// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

const FALLBACK_PATH = '/'

// The page to open after signing in. Only a path of this app is accepted – never another origin
// (`//evil.example`, `/\evil.example`, `https://…`), so the sign-in link cannot be used as an open redirect.
export const safeRedirect = (redirect: string | undefined): string => {
  // Browsers drop tabs and newlines in URLs and read a backslash as a slash, which would turn '/\t/x' into '//x'.
  // eslint-disable-next-line no-control-regex -- the control characters are exactly what is rejected
  if (!redirect?.startsWith('/') || /[\\\u0000-\u001F]/.test(redirect)) {
    return FALLBACK_PATH
  }

  try {
    const url = new URL(redirect, window.location.origin)
    return url.origin === window.location.origin ? `${url.pathname}${url.search}${url.hash}` : FALLBACK_PATH
  } catch {
    return FALLBACK_PATH
  }
}
