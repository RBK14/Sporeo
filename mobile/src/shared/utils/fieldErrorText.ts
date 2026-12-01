// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type ParseKeys, type TFunction } from 'i18next'

// The text under a field. Its error message is an i18n key: of a rule checked by zod, or of the code of a rule the API
// checked (see applyFieldErrors).
export const fieldErrorText = (t: TFunction, message: string | undefined): string | undefined =>
  message && t(message as ParseKeys)
