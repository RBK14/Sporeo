import common from './common'
import fixtures from './fixtures'

const en = { common, fixtures }

export default en

// English is the source language – every other locale must provide the same keys.
type DeepStringRecord<T> = { [K in keyof T]: T[K] extends string ? string : DeepStringRecord<T[K]> }

export type Translation = DeepStringRecord<typeof en>
