// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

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
// and league, so changes made on other catalog pages can still be saved. Snapshots are refreshed by `sync`
// whenever their page is loaded again.
export type MonitoringDraft = Readonly<Record<string, MonitoringChange>>

export type MonitoringDraftAction =
  | { type: 'toggle'; sport: CatalogSport; league: CatalogLeague; isMonitored: boolean }
  | { type: 'sync'; sports: readonly CatalogSport[] }
  | { type: 'reset' }

export const emptyMonitoringDraft: MonitoringDraft = {}

const getProviderIdentity = ({ providerKey, providerId }: { providerKey: string; providerId: string }) =>
  `${providerKey}:${providerId}`

export const monitoringDraftReducer = (draft: MonitoringDraft, action: MonitoringDraftAction): MonitoringDraft => {
  switch (action.type) {
    case 'toggle': {
      const { sport, league, isMonitored } = action
      const key = getProviderIdentity(league)
      const next = { ...draft }

      // Switching back to the value from the API is not a change any more.
      if (isMonitored === league.isMonitored) {
        delete next[key]
      } else {
        next[key] = { sport, league, isMonitored }
      }

      return next
    }
    case 'sync': {
      // Fresh API data replaces the snapshots (e.g. a league imported meanwhile gets its id) and drops changes
      // the server already has. The draft keeps its identity when nothing changed.
      let next: Record<string, MonitoringChange> | undefined

      for (const sport of action.sports) {
        for (const league of sport.leagues) {
          const key = getProviderIdentity(league)
          const change = draft[key]

          if (!change || (change.sport === sport && change.league === league)) {
            continue
          }

          next ??= { ...draft }

          if (change.isMonitored === league.isMonitored) {
            delete next[key]
          } else {
            next[key] = { sport, league, isMonitored: change.isMonitored }
          }
        }
      }

      return next ?? draft
    }
    case 'reset':
      return emptyMonitoringDraft
  }
}

export const getChangesCount = (draft: MonitoringDraft): number => Object.keys(draft).length

// Compared with the given (current) league, so a change the server already has is not highlighted before `sync`.
export const isLeagueChanged = (draft: MonitoringDraft, league: CatalogLeague): boolean => {
  const change = draft[getProviderIdentity(league)]

  return change !== undefined && change.isMonitored !== league.isMonitored
}

export const isLeagueMonitored = (draft: MonitoringDraft, league: CatalogLeague): boolean =>
  draft[getProviderIdentity(league)]?.isMonitored ?? league.isMonitored

// Only changed leagues are sent – the API leaves leagues missing from the request untouched.
export const buildUpdateMonitoringRequest = (draft: MonitoringDraft): UpdateMonitoringRequest => {
  const sportsByKey = new Map<string, UpdateMonitoringSportRequest>()

  for (const { sport, league, isMonitored } of Object.values(draft)) {
    const sportKey = getProviderIdentity(sport)
    let sportRequest = sportsByKey.get(sportKey)

    if (!sportRequest) {
      sportRequest = { id: sport.id, providerId: sport.providerId, providerKey: sport.providerKey, leagues: [] }
      sportsByKey.set(sportKey, sportRequest)
    }

    sportRequest.leagues.push({
      id: league.id,
      providerId: league.providerId,
      providerKey: league.providerKey,
      isMonitored,
    })
  }

  return { sports: [...sportsByKey.values()] }
}
