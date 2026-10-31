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

// The language picked in the switcher, kept for the next visit.
const LANGUAGE_KEY = 'sporeo.language'

const resources = {
  en: { translation: en },
  pl: { translation: pl },
} satisfies Record<LanguageCode, unknown>

const isLanguageCode = (value: string | null | undefined): value is LanguageCode =>
  LANGUAGES.some(({ code }) => code === value)

const readStoredLanguage = (): string | null => {
  try {
    return localStorage.getItem(LANGUAGE_KEY)
  } catch {
    // The storage is blocked (e.g. by the privacy settings): the browser language decides.
    return null
  }
}

// The language picked before, else the first supported one of the browser (any pl-* is Polish), else English.
const detectLanguage = (): LanguageCode => {
  const stored = readStoredLanguage()
  if (isLanguageCode(stored)) {
    return stored
  }

  return navigator.languages.map((language) => language.split('-')[0]).find(isLanguageCode) ?? DEFAULT_LANGUAGE
}

void i18n.use(initReactI18next).init({
  resources,
  lng: detectLanguage(),
  fallbackLng: DEFAULT_LANGUAGE,
  interpolation: { escapeValue: false },
})

document.documentElement.lang = i18n.language
i18n.on('languageChanged', (language) => {
  document.documentElement.lang = language

  try {
    localStorage.setItem(LANGUAGE_KEY, language)
  } catch {
    // Not kept: the next visit starts from the browser language again.
  }
})

// BCP 47 locale of the active language, used for Intl formatting.
export const getIntlLocale = (): string =>
  LANGUAGES.find(({ code }) => code === i18n.language)?.locale ?? LANGUAGES[0].locale

export default i18n
