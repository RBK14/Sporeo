// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

// Plural keys list every Polish form (_one, _few, _many, _other) – the source locale defines the Translation type.
export default {
  description: 'Sports and leagues offered by the data provider. The catalog is refreshed every 12 hours.',
  info: 'Enabling monitoring imports the missing sport and league, and the first fixture sync starts in the background.',
  empty: 'The provider catalog is empty.',
  unavailableTitle: 'Catalog unavailable',
  unavailable: 'The provider catalog has not been loaded yet. It usually takes up to a minute – try again or request a refresh.',
  refresh: 'Refresh catalog',
  refreshRequested: 'Refresh requested. The new catalog will appear shortly.',
  noLeagues: 'This sport has no leagues.',
  importedSport: 'Imported',
  importedLeague: 'Imported',
  leagueStats_one: '{{count}} league · {{monitored}} monitored',
  leagueStats_few: '{{count}} leagues · {{monitored}} monitored',
  leagueStats_many: '{{count}} leagues · {{monitored}} monitored',
  leagueStats_other: '{{count}} leagues · {{monitored}} monitored',
  columns: {
    league: 'League',
    providerId: 'Provider ID',
    providerKey: 'Provider key',
    status: 'Status',
    monitor: 'Monitor',
  },
  monitorLeague: 'Monitor {{name}}',
  changes_one: '{{count}} unsaved change',
  changes_few: '{{count}} unsaved changes',
  changes_many: '{{count}} unsaved changes',
  changes_other: '{{count}} unsaved changes',
  discard: 'Discard',
  save: 'Save',
  saved: 'Monitoring changes saved.',
  staleData: 'The catalog could not be reloaded – the data shown may be out of date.',
  retry: 'Try again',
  firstPage: 'Go to first page',
  unsavedChanges: 'You have unsaved monitoring changes. Leave the page and discard them?',
  pagination: {
    sportsPerPage: 'Sports per page:',
  },
} as const
