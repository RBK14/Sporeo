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
  actions: {
    done: 'Done',
  },
  location: {
    title: 'Location access needed',
    body: 'Sporeo shows events around you. Allow location access to see the map and the list of events.',
    blockedBody: 'Location access is turned off for Sporeo. Turn it on in the system settings to see events near you.',
    grant: 'Allow location access',
    openSettings: 'Open settings',
    locating: 'Finding your location…',
    unavailableTitle: 'Location unavailable',
    unavailableBody: 'Your position could not be determined. Make sure location services are on.',
  },
} as const
