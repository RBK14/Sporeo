import { type Translation } from '../en'

const landing: Translation['landing'] = {
  headline: 'Wszystkie wydarzenia sportowe w Twojej okolicy',
  description:
    'Sporeo pokazuje nadchodzące wydarzenia sportowe na mapie i liście. Zapisz mecze, które Cię interesują, a przypomnimy Ci o nich przed ich rozpoczęciem.',
  cta: 'Pobierz aplikację',
  features: {
    nearby: {
      title: 'Wydarzenia w pobliżu',
      description: 'Przeglądaj nadchodzące wydarzenia na mapie lub liście i sprawdź, jak daleko się odbywają.',
    },
    favourites: {
      title: 'Ulubione mecze',
      description: 'Zapisuj mecze, które Cię interesują, i miej je wszystkie w jednym miejscu.',
    },
    notifications: {
      title: 'Powiadomienia',
      description: 'Dostań powiadomienie przed rozpoczęciem, żeby nie przegapić żadnego meczu.',
    },
  },
}

export default landing
