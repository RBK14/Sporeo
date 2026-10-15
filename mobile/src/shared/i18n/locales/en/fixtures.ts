export default {
  title: 'Fixtures nearby',
  // English only uses one/other – few/many exist because Polish needs them and every locale shares en's keys.
  count_one: '{{count}} fixture',
  count_few: '{{count}} fixtures',
  count_many: '{{count}} fixtures',
  count_other: '{{count}} fixtures',
  view: {
    map: 'Map',
    list: 'List',
  },
  search: {
    placeholder: 'Search location',
  },
  filters: {
    open: 'Filters',
    sport: 'Sport',
    league: 'League',
    all: 'All',
    allLeagues: 'All',
    dates: 'Dates',
    dateFrom: 'From',
    dateTo: 'To',
    clearDate: 'Clear date',
    radius: 'Search radius',
    clear: 'Clear filters',
  },
  map: {
    searchArea: 'Search this area',
    myLocation: 'Back to my location',
    close: 'Close',
    loadingMore: 'Loading more events…',
    expand: 'Show more',
    collapse: 'Show less',
  },
  card: {
    imagePlaceholder: 'No event photo',
  },
  empty: {
    title: 'No events found',
    body: 'Try a larger radius or different filters.',
  },
} as const
