import {
  type UpdateMonitoringRequest,
  type UpdateMonitoringSportRequest,
} from '../api/generated/models'
import { type CatalogLeague, type CatalogSport } from './catalog.types'

interface MonitoringChange {
  sport: CatalogSport
  league: CatalogLeague
  isMonitored: boolean
}

// Unsaved monitoring changes keyed by the league's provider identity. Each entry keeps a snapshot of its sport
// and league, so changes made on other catalog pages can still be saved.
export type MonitoringDraft = Readonly<Record<string, MonitoringChange>>

export type MonitoringDraftAction =
  | { type: 'toggle'; sport: CatalogSport; league: CatalogLeague; isMonitored: boolean }
  | { type: 'reset' }

export const emptyMonitoringDraft: MonitoringDraft = {}

const getProviderKey = ({ providerName, providerId }: { providerName: string; providerId: string }) =>
  `${providerName}:${providerId}`

export const monitoringDraftReducer = (draft: MonitoringDraft, action: MonitoringDraftAction): MonitoringDraft => {
  switch (action.type) {
    case 'toggle': {
      const { sport, league, isMonitored } = action
      const key = getProviderKey(league)
      const next = { ...draft }

      // Switching back to the value from the API is not a change any more.
      if (isMonitored === league.isMonitored) {
        delete next[key]
      } else {
        next[key] = { sport, league, isMonitored }
      }

      return next
    }
    case 'reset':
      return emptyMonitoringDraft
  }
}

export const getChangesCount = (draft: MonitoringDraft): number => Object.keys(draft).length

export const isLeagueChanged = (draft: MonitoringDraft, league: CatalogLeague): boolean =>
  getProviderKey(league) in draft

export const isLeagueMonitored = (draft: MonitoringDraft, league: CatalogLeague): boolean =>
  draft[getProviderKey(league)]?.isMonitored ?? league.isMonitored

// Only changed leagues are sent – the API leaves leagues missing from the request untouched.
export const buildUpdateMonitoringRequest = (draft: MonitoringDraft): UpdateMonitoringRequest => {
  const sportsByKey = new Map<string, UpdateMonitoringSportRequest>()

  for (const { sport, league, isMonitored } of Object.values(draft)) {
    const sportKey = getProviderKey(sport)
    let sportRequest = sportsByKey.get(sportKey)

    if (!sportRequest) {
      sportRequest = { id: sport.id, providerId: sport.providerId, providerName: sport.providerName, leagues: [] }
      sportsByKey.set(sportKey, sportRequest)
    }

    sportRequest.leagues.push({
      id: league.id,
      providerId: league.providerId,
      providerName: league.providerName,
      isMonitored,
    })
  }

  return { sports: [...sportsByKey.values()] }
}
