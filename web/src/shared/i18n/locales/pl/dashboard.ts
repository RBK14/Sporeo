import { type Translation } from '../en'

const dashboard: Translation['dashboard'] = {
  greeting: 'Dzień dobry 👋',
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
    postponedOrCancelledFixtures: 'Przełożone / odwołane',
  },
  recentFixtures: {
    title: 'Ostatnio zmienione wydarzenia',
    lastChanged: 'Zmieniono {{date}}',
    empty: 'Brak ostatnio zmienionych wydarzeń.',
  },
  fixturesBySport: {
    title: 'Wydarzenia wg sportu',
    legend: 'Pełny słupek: wszystkie · wypełniona część: nadchodzące',
    tooltip: 'Wszystkie: {{fixtures}} · nadchodzące: {{upcoming}}',
    empty: 'Brak sportów.',
  },
}

export default dashboard
