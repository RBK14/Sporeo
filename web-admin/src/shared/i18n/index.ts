// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import i18n from 'i18next'
import { initReactI18next } from 'react-i18next'

import en from './locales/en'
import pl from './locales/pl'

// To add a language: create locales/<code>/ (the Translation type flags missing keys) and register it here.
export const LANGUAGES = [
  { code: 'en', label: 'English', locale: 'en-GB' },
  { code: 'pl', label: 'Polski', locale: 'pl-PL' },
] as const

export type LanguageCode = (typeof LANGUAGES)[number]['code']

export const DEFAULT_LANGUAGE: LanguageCode = 'en'

const resources = {
  en: { translation: en },
  pl: { translation: pl },
} satisfies Record<LanguageCode, unknown>

void i18n.use(initReactI18next).init({
  resources,
  lng: DEFAULT_LANGUAGE,
  fallbackLng: DEFAULT_LANGUAGE,
  interpolation: { escapeValue: false },
})

document.documentElement.lang = i18n.language
i18n.on('languageChanged', (language) => {
  document.documentElement.lang = language
})

// BCP 47 locale of the active language, used for Intl formatting.
export const getIntlLocale = (): string =>
  LANGUAGES.find(({ code }) => code === i18n.language)?.locale ?? LANGUAGES[0].locale

export default i18n
