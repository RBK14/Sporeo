// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import auth from './auth'
import catalog from './catalog'
import common from './common'
import dashboard from './dashboard'
import errors from './errors'
import fixtures from './fixtures'
import layout from './layout'
import leagues from './leagues'
import sports from './sports'
import venues from './venues'

const en = { auth, catalog, common, dashboard, errors, fixtures, layout, leagues, sports, venues }

export default en

// English is the source language – every other locale must provide the same keys.
type DeepStringRecord<T> = { [K in keyof T]: T[K] extends string ? string : DeepStringRecord<T[K]> }

export type Translation = DeepStringRecord<typeof en>
