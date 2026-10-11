export default {
  fixtureStatus: {
    Scheduled: 'Scheduled',
    Postponed: 'Postponed',
    Cancelled: 'Cancelled',
    Finished: 'Finished',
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
