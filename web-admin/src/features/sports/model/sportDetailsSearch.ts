// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { z } from 'zod'

import { pageNumberSchema } from '@/shared/model/pagingSearch'

// Leagues shown per page in the leagues card of the sport details page.
export const SPORT_LEAGUES_PAGE_SIZE = 10

export const sportDetailsSearchDefaults = { leaguesPage: 1 } as const

// URL search params of the sport details page: the page of its leagues card.
export const sportDetailsSearchSchema = z.object({
  leaguesPage: pageNumberSchema,
})

export type SportDetailsSearch = z.infer<typeof sportDetailsSearchSchema>
