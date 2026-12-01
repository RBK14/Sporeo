// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { getIntlLocale } from '@/shared/i18n'

// Intl formatters are costly to create – keep one per locale.
const dateTimeFormatters = new Map<string, Intl.DateTimeFormat>()
const numberFormatters = new Map<string, Intl.NumberFormat>()

const getDateTimeFormatter = (locale: string) => {
  let formatter = dateTimeFormatters.get(locale)

  if (!formatter) {
    formatter = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeStyle: 'short' })
    dateTimeFormatters.set(locale, formatter)
  }

  return formatter
}

const getNumberFormatter = (locale: string) => {
  let formatter = numberFormatters.get(locale)

  if (!formatter) {
    formatter = new Intl.NumberFormat(locale)
    numberFormatters.set(locale, formatter)
  }

  return formatter
}

export const formatDateTime = (iso: string): string => {
  const date = new Date(iso)

  if (Number.isNaN(date.getTime())) {
    return '—'
  }

  return getDateTimeFormatter(getIntlLocale()).format(date)
}

export const formatNumber = (value: number): string => getNumberFormatter(getIntlLocale()).format(value)
