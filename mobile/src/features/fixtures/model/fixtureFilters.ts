import { type Coordinates } from '@/shared/hooks/useDeviceLocation'

// The nearby endpoint accepts a radius of at most 100 km.
export const MIN_RADIUS_KM = 5
export const MAX_RADIUS_KM = 100
export const RADIUS_STEP_KM = 5
// Wide enough by default for a full map and list.
export const DEFAULT_RADIUS_KM = 50

export interface FixtureFilters {
  sportId: string | null
  leagueId: string | null
  // Local calendar days as yyyy-mm-dd. Past days are not listed, so the range starts today at the earliest.
  dateFrom: string
  dateTo: string | null
  radiusKm: number
}

// Computed on every call so the default rolls over at midnight.
export const getDefaultFixtureFilters = (): FixtureFilters => ({
  sportId: null,
  leagueId: null,
  dateFrom: todayKey(),
  dateTo: null,
  radiusKm: DEFAULT_RADIUS_KM,
})

// Route search params shared by the map and the list. Everything is optional and a string.
export type FixtureSearchParams = {
  sportId?: string
  leagueId?: string
  from?: string
  to?: string
  radiusKm?: string
  // Set by a searched place; without them the device position is the search origin.
  lat?: string
  lng?: string
  // Name of the searched place shown in the search bar.
  place?: string
}

// The search origin with the name of the searched place, if it came from the location search.
export interface SearchOrigin {
  coordinates: Coordinates
  label: string | null
}

const DATE_KEY_PATTERN = /^\d{4}-\d{2}-\d{2}$/

const asText = (value: string | undefined): string | null => (value && value.trim() ? value : null)

const asDateKey = (value: string | undefined): string | null =>
  value && DATE_KEY_PATTERN.test(value) && fromDateKey(value) ? value : null

const asNumberInRange = (value: string | undefined, min: number, max: number): number | null => {
  const number = value === undefined ? Number.NaN : Number(value)
  return Number.isFinite(number) && number >= min && number <= max ? number : null
}

// Invalid values fall back to the defaults instead of failing – the params can come from a deep link.
export const parseFixtureFilters = (params: FixtureSearchParams): FixtureFilters => {
  const sportId = asText(params.sportId)
  const today = todayKey()
  const requestedFrom = asDateKey(params.from)
  // A missing or past start date is clamped to today (date keys compare as strings).
  const dateFrom = requestedFrom && requestedFrom > today ? requestedFrom : today
  const dateTo = asDateKey(params.to)
  const radiusKm = asNumberInRange(params.radiusKm, MIN_RADIUS_KM, MAX_RADIUS_KM)

  return {
    sportId,
    // A league only makes sense within a sport.
    leagueId: sportId ? asText(params.leagueId) : null,
    dateFrom,
    // A reversed range drops the end date.
    dateTo: dateTo && dateTo < dateFrom ? null : dateTo,
    radiusKm: radiusKm === null ? DEFAULT_RADIUS_KM : Math.round(radiusKm),
  }
}

export const parseSearchOrigin = (params: FixtureSearchParams): SearchOrigin | null => {
  const latitude = asNumberInRange(params.lat, -90, 90)
  const longitude = asNumberInRange(params.lng, -180, 180)
  return latitude === null || longitude === null
    ? null
    : { coordinates: { latitude, longitude }, label: asText(params.place) }
}

// Default values are left out so they do not clutter the route.
export const toFixtureSearchParams = (filters: FixtureFilters, origin: SearchOrigin | null): FixtureSearchParams => ({
  sportId: filters.sportId ?? undefined,
  leagueId: filters.leagueId ?? undefined,
  from: filters.dateFrom === todayKey() ? undefined : filters.dateFrom,
  to: filters.dateTo ?? undefined,
  radiusKm: filters.radiusKm === DEFAULT_RADIUS_KM ? undefined : String(filters.radiusKm),
  lat: origin ? origin.coordinates.latitude.toFixed(5) : undefined,
  lng: origin ? origin.coordinates.longitude.toFixed(5) : undefined,
  place: origin?.label ?? undefined,
})

export const hasActiveFilters = (filters: FixtureFilters): boolean =>
  filters.sportId !== null ||
  filters.dateFrom !== todayKey() ||
  filters.dateTo !== null ||
  filters.radiusKm !== DEFAULT_RADIUS_KM

const pad = (value: number) => String(value).padStart(2, '0')

export const toDateKey = (date: Date): string =>
  `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`

export const todayKey = (): string => toDateKey(new Date())

// The local calendar day `days` after today.
export const addDaysKey = (days: number): string => {
  const date = new Date()
  date.setDate(date.getDate() + days)
  return toDateKey(date)
}

// Local midnight of a yyyy-mm-dd key, or null for an impossible date.
export function fromDateKey(key: string): Date | null {
  const [year, month, day] = key.split('-').map(Number)
  const date = new Date(year, month - 1, day)
  return date.getFullYear() === year && date.getMonth() === month - 1 && date.getDate() === day ? date : null
}
