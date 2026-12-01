// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import account from './account'
import auth from './auth'
import common from './common'
import errors from './errors'
import fixtures from './fixtures'
import home from './home'
import venues from './venues'

const en = { account, auth, common, errors, fixtures, home, venues }

export default en

// English is the source language – every other locale must provide the same keys.
type DeepStringRecord<T> = { [K in keyof T]: T[K] extends string ? string : DeepStringRecord<T[K]> }

export type Translation = DeepStringRecord<typeof en>
