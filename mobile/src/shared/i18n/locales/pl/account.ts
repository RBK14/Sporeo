// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type Translation } from '../en'

export default {
  profile: {
    title: 'Profil',
    guestTitle: 'Twoje konto Sporeo',
    guestBody:
      'Zaloguj się, aby zapisywać ulubione mecze i dostawać przypomnienia przed ich startem. Przeglądanie wydarzeń pozostaje otwarte dla wszystkich.',
    memberSince: 'W Sporeo od {{date}}',
    sections: {
      session: 'Logowanie',
      legal: 'Informacje prawne',
      danger: 'Strefa zagrożenia',
    },
  },
  legal: {
    mapsTerms: 'Warunki korzystania z Google Maps',
    privacy: 'Polityka prywatności Google',
    description: 'Wyszukiwanie lokalizacji korzysta z Google Maps.',
  },
  editName: {
    action: 'Zmień nazwę wyświetlaną',
    title: 'Nazwa wyświetlana',
    save: 'Zapisz',
  },
  signOut: {
    action: 'Wyloguj się',
    description: 'Tylko na tym urządzeniu.',
  },
  signOutEverywhere: {
    action: 'Wyloguj ze wszystkich urządzeń',
    description: 'Na każdym urządzeniu zalogowanym na Twoje konto.',
    title: 'Wylogować wszędzie?',
    body: 'Każde urządzenie zalogowane na Twoje konto, także to, będzie wymagać ponownego logowania. Na pozostałych urządzeniach może to potrwać do 10 minut.',
    confirm: 'Wyloguj wszędzie',
    done: 'Wylogowano Cię ze wszystkich urządzeń.',
  },
  deleteAccount: {
    action: 'Usuń konto',
    description: 'Usuwa konto i jego dane na zawsze.',
    title: 'Usuń konto',
    warningTitle: 'Tego nie da się cofnąć',
    consequences: {
      data: 'Konto i profil zostaną usunięte od razu i na zawsze.',
      sessions: 'Każde urządzenie zalogowane na Twoje konto zostanie wylogowane.',
      email: 'Później możesz założyć nowe, puste konto na ten sam adres e-mail.',
    },
    passwordPrompt: 'Podaj hasło, aby potwierdzić, że to Ty.',
    submit: 'Usuń moje konto',
    done: 'Twoje konto zostało usunięte.',
  },
} as const satisfies Translation['account']
