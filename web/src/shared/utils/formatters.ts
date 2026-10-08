import { getIntlLocale } from '@/shared/i18n'

export const formatDateTime = (iso: string): string => {
  const date = new Date(iso)

  if (Number.isNaN(date.getTime())) {
    return '—'
  }

  return new Intl.DateTimeFormat(getIntlLocale(), { dateStyle: 'medium', timeStyle: 'short' }).format(date)
}

export const formatNumber = (value: number): string => new Intl.NumberFormat(getIntlLocale()).format(value)
