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
  states: {
    loading: 'Loading…',
    errorTitle: 'Something went wrong',
    errorMessage: 'The data could not be loaded. Please try again later.',
  },
} as const
