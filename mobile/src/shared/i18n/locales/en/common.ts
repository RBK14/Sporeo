export default {
  appName: 'Sporeo',
  screens: {
    fixtures: 'Events',
  },
  states: {
    loading: 'Loading…',
    empty: 'Nothing here yet.',
    errorTitle: 'Something went wrong',
    errorMessage: 'The data could not be loaded. Please try again later.',
    retry: 'Try again',
  },
} as const
