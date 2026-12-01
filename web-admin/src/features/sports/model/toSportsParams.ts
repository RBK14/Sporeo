// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type GetAdminSportsParams } from '../api/generated/models'
import { type SportsSearch } from './sportsSearch'

// Filters left undefined are not sent (axios skips undefined params).
export const toSportsParams = (search: SportsSearch): GetAdminSportsParams => ({
  PageNumber: search.page,
  PageSize: search.pageSize,
  SearchTerm: search.search,
  ProviderKey: search.provider,
  IncludeDeleted: search.deleted,
})
