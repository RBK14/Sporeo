// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { getLocales } from 'expo-localization'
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

const isSupportedLanguage = (code: string | null): code is LanguageCode =>
  LANGUAGES.some((language) => language.code === code)

// The device's preferred languages in order (iOS/Android settings) – the first supported one wins.
export const detectDeviceLanguage = (): LanguageCode =>
  getLocales()
    .map(({ languageCode }) => languageCode)
    .find(isSupportedLanguage) ?? DEFAULT_LANGUAGE

void i18n.use(initReactI18next).init({
  resources,
  lng: detectDeviceLanguage(),
  fallbackLng: DEFAULT_LANGUAGE,
  // React Native renders text, not HTML – nothing to escape.
  interpolation: { escapeValue: false },
})

// BCP 47 locale of the active language, used for Intl formatting.
export const getIntlLocale = (): string =>
  LANGUAGES.find(({ code }) => code === i18n.language)?.locale ?? LANGUAGES[0].locale

export default i18n
