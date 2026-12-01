// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

export default {
  fixtureStatus: {
    Scheduled: 'Scheduled',
    Live: 'Live',
    Postponed: 'Postponed',
    Cancelled: 'Cancelled',
    Finished: 'Finished',
    Unknown: 'Unknown',
  },
  syncState: {
    Synced: 'Synced',
    ManuallyLocked: 'Manually locked',
    LocalOnly: 'Local only',
  },
  geocodingStatus: {
    Pending: 'Pending',
    Resolved: 'Located',
    NotFound: 'Not found',
    Failed: 'Failed',
  },
  provider: {
    none: 'No provider',
    id: 'Provider ID: {{id}}',
    all: 'All',
  },
  deletedOn: 'Deleted on {{date}}',
  // Parts of the details pages designed ahead of the API.
  details: {
    comingSoon: 'Coming soon',
    comingSoonHint: 'Not supported by the API yet.',
    cover: {
      add: 'Add cover photo',
    },
    description: {
      title: 'Description',
    },
    gallery: {
      title: 'Photos',
      add: 'Add photos',
    },
  },
  yes: 'Yes',
  no: 'No',
  pagination: {
    displayedRows: '{{from}}–{{to}} of {{count}}',
    first: 'Go to first page',
    previous: 'Go to previous page',
    next: 'Go to next page',
    last: 'Go to last page',
  },
  states: {
    loading: 'Loading…',
    errorTitle: 'Something went wrong',
    errorMessage: 'The data could not be loaded. Please try again later.',
  },
} as const
