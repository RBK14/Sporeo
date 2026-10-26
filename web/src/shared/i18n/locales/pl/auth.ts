import { type Translation } from '../en'

const auth: Translation['auth'] = {
  backToSignIn: 'Wróć do logowania',
  retryIn: 'Spróbuj ponownie za {{seconds}} s',
  form: {
    email: 'E-mail',
    password: 'Hasło',
    newPassword: 'Nowe hasło',
    confirmPassword: 'Powtórz nowe hasło',
    errors: {
      emailRequired: 'Podaj adres e-mail.',
      emailInvalid: 'Podaj poprawny adres e-mail.',
      passwordRequired: 'Podaj hasło.',
      passwordRules: 'Użyj co najmniej 8 znaków, w tym cyfry, małej i wielkiej litery.',
      passwordsDoNotMatch: 'Hasła nie są takie same.',
    },
  },
  requestFailures: {
    validation: 'Dane zostały odrzucone. Sprawdź wartości i spróbuj ponownie.',
    rateLimited: 'Zbyt wiele prób. Spróbuj ponownie później.',
    network: 'Brak połączenia z serwerem. Sprawdź połączenie i spróbuj ponownie.',
    unknown: 'Coś poszło nie tak. Spróbuj ponownie.',
  },
  signIn: {
    title: 'Logowanie',
    subtitle: 'Zaloguj się kontem administratora.',
    submit: 'Zaloguj',
    forgotPassword: 'Nie pamiętasz hasła?',
    resendConfirmation: 'Wyślij nowy link potwierdzający',
    confirmationSent: 'Jeśli konto wymaga potwierdzenia, nowy link jest już w drodze do Twojej skrzynki.',
    failures: {
      invalidCredentials: 'Nieprawidłowy adres e-mail lub hasło.',
      lockedOut: 'Konto jest tymczasowo zablokowane po zbyt wielu nieudanych próbach. Spróbuj ponownie później.',
      emailNotConfirmed: 'Potwierdź adres e-mail przed zalogowaniem.',
      sessionExpired: 'Sesja wygasła. Zaloguj się ponownie.',
      rateLimited: 'Zbyt wiele prób logowania.',
      network: 'Brak połączenia z serwerem. Sprawdź połączenie i spróbuj ponownie.',
      unknown: 'Nie udało się zalogować. Spróbuj ponownie.',
      forbidden: 'To konto nie ma dostępu do panelu administratora.',
    },
    ended: {
      expired: 'Twoja sesja wygasła. Zaloguj się ponownie.',
      forbidden: 'To konto nie ma dostępu do panelu administratora.',
      unavailable: 'Nie udało się przywrócić sesji, bo serwer jest niedostępny. Spróbuj ponownie później.',
    },
  },
  forgotPassword: {
    title: 'Reset hasła',
    description: 'Podaj adres e-mail konta, a wyślemy link do ustawienia nowego hasła.',
    submit: 'Wyślij link',
    sent: 'Jeśli konto o tym adresie istnieje, link do resetu hasła jest już w drodze. Jest ważny przez godzinę.',
  },
  resetPassword: {
    title: 'Ustaw nowe hasło',
    description: 'Wybierz nowe hasło do swojego konta.',
    submit: 'Ustaw hasło',
    success: 'Hasło zostało zmienione. Możesz zalogować się nowym hasłem.',
    invalidLink: 'Ten link jest nieprawidłowy lub wygasł.',
    requestNew: 'Poproś o nowy link',
  },
  confirmEmail: {
    title: 'Potwierdzenie e-maila',
    pending: 'Potwierdzamy Twój adres e-mail…',
    success: 'Adres e-mail został potwierdzony. Możesz się zalogować.',
    retry: 'Spróbuj ponownie',
    invalidLink: 'Ten link potwierdzający jest nieprawidłowy lub wygasł. Podaj adres e-mail, aby otrzymać nowy.',
    resendSubmit: 'Wyślij nowy link',
    resendSent: 'Jeśli konto wymaga potwierdzenia, nowy link jest już w drodze do Twojej skrzynki.',
  },
}

export default auth
