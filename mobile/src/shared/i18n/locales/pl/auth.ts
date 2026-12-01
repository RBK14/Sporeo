// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type Translation } from '../en'

export default {
  close: 'Zamknij',
  session: {
    expired: 'Twoja sesja wygasła. Zaloguj się ponownie.',
  },
  form: {
    email: 'E-mail',
    password: 'Hasło',
    confirmPassword: 'Powtórz hasło',
    displayName: 'Nazwa wyświetlana',
    showPassword: 'Pokaż hasło',
    hidePassword: 'Ukryj hasło',
    passwordHint: 'Co najmniej 8 znaków, w tym cyfra, mała i wielka litera.',
    displayNameHint: 'Widoczna dla innych użytkowników, od 2 do 50 znaków.',
    errors: {
      emailRequired: 'Podaj adres e-mail.',
      emailInvalid: 'Podaj poprawny adres e-mail.',
      passwordRequired: 'Podaj hasło.',
      passwordRules: 'Użyj co najmniej 8 znaków, w tym cyfry, małej i wielkiej litery.',
      passwordsDoNotMatch: 'Hasła nie są takie same.',
      displayNameLength: 'Użyj od 2 do 50 znaków.',
    },
  },
  signIn: {
    title: 'Witaj ponownie',
    subtitle: 'Zaloguj się, aby zapisywać ulubione mecze i dostawać przypomnienia przed ich startem.',
    submit: 'Zaloguj się',
    forgotPassword: 'Nie pamiętasz hasła?',
    noAccount: 'Nie masz konta?',
    register: 'Załóż je',
    resendConfirmation: 'Wyślij nowy link potwierdzający',
    confirmationSent: 'Jeśli konto wymaga potwierdzenia, nowy link jest już w drodze do Twojej skrzynki.',
  },
  register: {
    title: 'Załóż konto',
    subtitle: 'Zapisuj ważne dla Ciebie mecze i nie przegap żadnego początku.',
    submit: 'Załóż konto',
    hasAccount: 'Masz już konto?',
    signIn: 'Zaloguj się',
    created: {
      title: 'Konto jest gotowe',
      body: 'Zaloguj się swoim adresem e-mail i hasłem.',
    },
    confirmEmail: {
      title: 'Sprawdź skrzynkę',
      body: 'Wysłaliśmy link potwierdzający na adres {{email}}. Potwierdź adres, a potem się zaloguj.',
    },
  },
  forgotPassword: {
    title: 'Zresetuj hasło',
    subtitle: 'Podaj adres e-mail swojego konta, a wyślemy Ci link do ustawienia nowego hasła.',
    submit: 'Wyślij link',
    sent: {
      title: 'Sprawdź skrzynkę',
      body: 'Jeśli to konto istnieje, link do zresetowania hasła jest już w drodze. Jest ważny przez godzinę i otworzy się w przeglądarce.',
    },
    backToSignIn: 'Wróć do logowania',
  },
} as const satisfies Translation['auth']
