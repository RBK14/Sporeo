// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { toCount } from '@/shared/utils/toCount'

import { type PagedResponseOfAdminFixtureListItemResponse } from '../api/generated/models'
import { type FixturesPageData } from './fixtures.types'

export const mapFixtures = (response: PagedResponseOfAdminFixtureListItemResponse): FixturesPageData => ({
  fixtures: response.items,
  totalCount: toCount(response.totalCount),
})
