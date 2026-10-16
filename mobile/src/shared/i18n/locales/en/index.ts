import common from './common'
import fixtures from './fixtures'
import home from './home'
import venues from './venues'

const en = { common, fixtures, home, venues }

export default en

// English is the source language – every other locale must provide the same keys.
type DeepStringRecord<T> = { [K in keyof T]: T[K] extends string ? string : DeepStringRecord<T[K]> }

export type Translation = DeepStringRecord<typeof en>
