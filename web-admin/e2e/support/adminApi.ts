// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type APIRequestContext, type APIResponse, expect } from '@playwright/test'

// `import type`: erased entirely, so the generated modules (and their @/ imports) are never loaded at runtime.
import type { AdminFixtureDetailsResponse, AdminFixtureListItemResponse } from '../../src/features/fixtures/api/generated/models'
import type { AdminLeagueListItemResponse } from '../../src/features/leagues/api/generated/models'
import type { AdminVenueListItemResponse } from '../../src/features/venues/api/generated/models'
import { e2eEnv } from './env'
import { requestTokens } from './session'

interface Paged<T> {
  items: T[]
  totalCount: number
}

export interface NamedItem {
  id: string
  name: string
}

// The responses are typed by the models Orval generates from the OpenAPI documents, the same ones the panel uses.
export type LeagueItem = AdminLeagueListItemResponse
export type VenueItem = AdminVenueListItemResponse
export type FixtureItem = AdminFixtureListItemResponse
export type FixtureDetails = AdminFixtureDetailsResponse

export interface NewVenue {
  name: string
  street?: string | null
  city?: string | null
  country?: string | null
  latitude?: number | null
  longitude?: number | null
}

export interface NewFixture {
  sportId: string
  leagueId?: string | null
  seasonId?: string | null
  name: string
  startDate: Date
  venueId?: string | null
}

// Arranges and checks data through the admin API behind the gateway, as the seeded administrator. The tests use it to
// prepare their own records and to verify effects the panel does not show (e.g. the public search of the mobile app);
// the scenario itself always goes through the panel.
export class AdminApi {
  private readonly request: APIRequestContext
  private readonly accessToken: string

  private constructor(request: APIRequestContext, accessToken: string) {
    this.request = request
    this.accessToken = accessToken
  }

  static async signIn(request: APIRequestContext): Promise<AdminApi> {
    const { accessToken } = await requestTokens(request, e2eEnv.admin)
    return new AdminApi(request, accessToken)
  }

  private get headers() {
    return { Authorization: `Bearer ${this.accessToken}` }
  }

  private async send<T>(method: 'GET' | 'POST' | 'PUT' | 'DELETE', path: string, data?: unknown): Promise<T> {
    const response: APIResponse = await this.request.fetch(`${e2eEnv.apiUrl}${path}`, {
      method,
      headers: this.headers,
      data,
    })
    expect(response.ok(), `${method} ${path} answered ${response.status()}: ${await response.text()}`).toBeTruthy()

    const body = await response.text()
    return (body ? JSON.parse(body) : undefined) as T
  }

  private async findByName<T extends NamedItem>(path: string, name: string): Promise<T | undefined> {
    const query = new URLSearchParams({ SearchTerm: name, PageSize: '100' })
    const { items } = await this.send<Paged<T>>('GET', `${path}?${query.toString()}`)
    return items.find((item) => item.name === name)
  }

  private async getByName<T extends NamedItem>(path: string, name: string): Promise<T> {
    const item = await this.findByName<T>(path, name)
    expect(item, `${path} has no "${name}"`).toBeDefined()
    return item!
  }

  sport = (name: string) => this.getByName<NamedItem>('/api/v1/admin/sports', name)

  league = (name: string) => this.getByName<LeagueItem>('/api/v1/admin/leagues', name)

  venue = (name: string) => this.getByName<VenueItem>('/api/v1/admin/venues', name)

  fixture = (name: string) => this.getByName<FixtureItem>('/api/v1/admin/fixtures', name)

  fixtureDetails = (id: string) => this.send<FixtureDetails>('GET', `/api/v1/admin/fixtures/${id}`)

  async createLeague(sportId: string, name: string, country: string | null = null): Promise<string> {
    const { id } = await this.send<{ id: string }>('POST', '/api/v1/admin/leagues', { sportId, name, country })
    return id
  }

  async createVenue(venue: NewVenue): Promise<string> {
    const { id } = await this.send<{ id: string }>('POST', '/api/v1/admin/venues', {
      street: null,
      city: null,
      country: null,
      latitude: null,
      longitude: null,
      ...venue,
    })
    return id
  }

  async createFixture({ startDate, ...fixture }: NewFixture): Promise<string> {
    const { id } = await this.send<{ id: string }>('POST', '/api/v1/admin/fixtures', {
      leagueId: null,
      seasonId: null,
      venueId: null,
      ...fixture,
      startDate: startDate.toISOString(),
    })
    return id
  }

  async changeFixtureStatus(id: string, status: string): Promise<void> {
    await this.send('PUT', `/api/v1/admin/fixtures/${id}/status`, { status })
  }

  // The public search of the mobile app (UC-01): the ids of the fixtures it returns around the point.
  async nearbyFixtureIds(latitude: number, longitude: number, radiusInMeters = 5_000): Promise<string[]> {
    const query = new URLSearchParams({
      Latitude: String(latitude),
      Longitude: String(longitude),
      RadiusInMeters: String(radiusInMeters),
    })
    const response = await this.request.get(`${e2eEnv.apiUrl}/api/v1/fixtures/nearby?${query.toString()}`)
    expect(response.ok(), `nearby answered ${response.status()}: ${await response.text()}`).toBeTruthy()

    const fixtures = (await response.json()) as NamedItem[]
    return fixtures.map(({ id }) => id)
  }
}

// A date relative to now, for fixtures that must stay upcoming or past whenever the tests run.
export const daysFromNow = (days: number): Date => new Date(Date.now() + days * 24 * 60 * 60 * 1000)
