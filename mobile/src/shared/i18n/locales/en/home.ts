export default {
  title: 'Upcoming fixtures nearby',
  subtitle: '{{distance}} · {{days}} days',
  empty: {
    title: 'No events nearby',
    body: 'There are no events within this distance in the coming days.',
  },
  errors: {
    offlineTitle: 'No internet connection',
    offlineBody: 'The events could not be requested. Check your connection and try again.',
    genericTitle: 'Could not load events',
    genericBody: 'Please try again later.',
  },
} as const
