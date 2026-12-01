// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

// Every test creates its own data under a unique name, so the tests neither depend on nor disturb each other and the
// shared database of the environment never has to be reset between them.
let counter = 0

const uniqueSuffix = () => `${Date.now().toString(36)}-${process.pid.toString(36)}-${(counter++).toString(36)}`

export const uniqueName = (prefix: string) => `e2e ${prefix} ${uniqueSuffix()}`

// The .test top-level domain is reserved, so no e-mail can ever leave for a real mailbox (MailPit catches them anyway).
export const uniqueEmail = (prefix = 'user') => `e2e-${prefix}-${uniqueSuffix()}@sporeo.test`
