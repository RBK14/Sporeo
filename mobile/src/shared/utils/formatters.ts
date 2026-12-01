// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { getIntlLocale } from '@/shared/i18n'

// Intl formatters are costly to create – keep one per locale and options set.
const formatters = new Map<string, unknown>()

const memoFormatter = <T>(cacheKey: string, create: () => T): T => {
  let formatter = formatters.get(cacheKey) as T | undefined

  if (!formatter) {
    formatter = create()
    formatters.set(cacheKey, formatter)
  }

  return formatter
}

const getDateTimeFormatter = (locale: string, key: string, options: Intl.DateTimeFormatOptions) =>
  memoFormatter(`date:${key}:${locale}`, () => new Intl.DateTimeFormat(locale, options))

const getNumberFormatter = (locale: string, key: string, options: Intl.NumberFormatOptions) =>
  memoFormatter(`number:${key}:${locale}`, () => new Intl.NumberFormat(locale, options))

const parseDate = (iso: string): Date | null => {
  const date = new Date(iso)
  return Number.isNaN(date.getTime()) ? null : date
}

export const formatDateTime = (iso: string): string => {
  const date = parseDate(iso)
  return date
    ? getDateTimeFormatter(getIntlLocale(), 'dateTime', { dateStyle: 'medium', timeStyle: 'short' }).format(date)
    : '—'
}

export const formatDate = (date: Date): string =>
  getDateTimeFormatter(getIntlLocale(), 'date', { dateStyle: 'medium' }).format(date)

// formatDate for an API date string – an unparsable value shows a dash instead of throwing.
export const formatIsoDate = (iso: string): string => {
  const date = parseDate(iso)
  return date ? formatDate(date) : '—'
}

export const formatTime = (iso: string): string => {
  const date = parseDate(iso)
  return date ? getDateTimeFormatter(getIntlLocale(), 'time', { timeStyle: 'short' }).format(date) : '—'
}

// Short day and time of an event ("Sat, 10 Oct · 11:30").
export const formatEventDateTime = (iso: string): string => {
  const date = parseDate(iso)

  if (!date) {
    return '—'
  }

  const day = getDateTimeFormatter(getIntlLocale(), 'eventDay', { weekday: 'short', day: 'numeric', month: 'short' })
  return `${day.format(date)} · ${formatTime(iso)}`
}

// Below 1 km in metres, otherwise in kilometres with one decimal under 10 km.
export const formatDistance = (km: number): string => {
  const locale = getIntlLocale()

  if (km < 1) {
    return getNumberFormatter(locale, 'meters', { style: 'unit', unit: 'meter', maximumFractionDigits: 0 }).format(
      Math.round(km * 1000),
    )
  }

  return getNumberFormatter(locale, km < 10 ? 'km1' : 'km0', {
    style: 'unit',
    unit: 'kilometer',
    maximumFractionDigits: km < 10 ? 1 : 0,
  }).format(km)
}

// Address parts joined with commas, skipping the unknown ones ("Main 1, Warsaw, Poland").
export const joinAddress = (...parts: (string | null | undefined)[]): string => parts.filter(Boolean).join(', ')
