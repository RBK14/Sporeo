// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type Translation } from '../en'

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

const pl: Translation = { auth, catalog, common, dashboard, errors, fixtures, layout, leagues, sports, venues }

export default pl
