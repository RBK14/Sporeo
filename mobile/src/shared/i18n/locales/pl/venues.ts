import { type Translation } from '../en'

export default {
  title: 'Obiekt',
  address: 'Adres',
  distance: 'Odległość',
  map: 'Obiekt na mapie – otwiera nawigację',
  imagePlaceholder: 'Brak zdjęcia obiektu',
  notFoundTitle: 'Nie znaleziono obiektu',
  notFoundBody: 'Ten obiekt już nie istnieje albo link jest nieprawidłowy.',
} as const satisfies Translation['venues']
