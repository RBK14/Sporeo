import { getIntlLocale } from '@/shared/i18n'

// Intl formatters are costly to create – keep one per locale.
const dateTimeFormatters = new Map<string, Intl.DateTimeFormat>()

const getDateTimeFormatter = (locale: string) => {
  let formatter = dateTimeFormatters.get(locale)

  if (!formatter) {
    formatter = new Intl.DateTimeFormat(locale, { dateStyle: 'medium', timeStyle: 'short' })
    dateTimeFormatters.set(locale, formatter)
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
