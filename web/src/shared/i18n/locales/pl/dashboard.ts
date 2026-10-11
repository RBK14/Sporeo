import { type Translation } from '../en'

const dashboard: Translation['dashboard'] = {
  subtitle: 'Przegląd stanu danych Sporeo',
  generatedOn: 'Dane z {{date}}',
  counters: {
    fixtures: 'Wydarzenia',
    sports: 'Sporty',
    leagues: 'Ligi',
    seasons: 'Sezony',
    monitoredLeagues: 'Monitorowane ligi',
    venuesNeedingReview: 'Obiekty do weryfikacji',
    manuallyLockedFixtures: 'Zablokowane ręcznie',
    manuallyLockedHint: 'Liczy tylko wydarzenia od dostawców. Lista pokazuje też ręcznie edytowane wydarzenia lokalne.',
    postponedOrCancelledFixtures: 'Przełożone / odwołane',
  },
  recentFixtures: {
    viewAll: 'Zobacz wszystkie',
    title: 'Ostatnio zmienione wydarzenia',
    lastChanged: 'Zmieniono {{date}}',
    empty: 'Brak ostatnio zmienionych wydarzeń.',
  },
  fixturesBySport: {
    title: 'Wydarzenia wg sportu',
    tooltip: 'Wydarzenia: {{fixtures}}',
    empty: 'Brak sportów.',
  },
}

export default dashboard
