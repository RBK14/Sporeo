// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

// View types of the fixtures pages. Fixtures are used as returned by the API; only the paging count is normalized
// in mapFixtures.
import { type ExternalProviderResponse } from '@/shared/api/generated/models'

import { type AdminFixtureListItemResponse } from '../api/generated/models'

export type Fixture = AdminFixtureListItemResponse

export interface FixturesPageData {
  fixtures: Fixture[]
  // Number of fixtures matching the filters across all pages.
  totalCount: number
}

// Commands confirmed in a dialog and sent without a body.
export type FixtureCommand = 'unlock' | 'delete'

// The status change is offered only on the details page.
export type FixtureDialogKind = 'edit' | 'status' | FixtureCommand

// What the dialogs show about the fixture – available both on a list row and on the details page.
export interface FixtureDialogTarget {
  id: string
  name: string
  status: string
  externalProvider: ExternalProviderResponse | null
}

// The dialog opened for a fixture.
export interface FixtureDialog {
  kind: FixtureDialogKind
  fixture: FixtureDialogTarget
}
