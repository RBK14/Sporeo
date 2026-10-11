import { type ExternalProviderResponse } from '@/shared/api/generated/models'

import { type AdminFixtureDetailsResponse } from '../api/generated/models'
import { type Fixture, type FixtureDialogKind } from './fixtures.types'

// Availability of the admin actions as documented by the Fixtures API. The API stays the authority – a fixture
// changed meanwhile is rejected with 409 and handled as a conflict.

// What the rules need to know about a fixture – the list item and the details carry it in different shapes.
export interface FixtureActionState {
  status: string
  isDeleted: boolean
  isManuallyEdited: boolean
  externalProvider: ExternalProviderResponse | null
}

export const fromFixtureListItem = (fixture: Fixture): FixtureActionState => ({
  status: fixture.status,
  isDeleted: fixture.audit.isDeleted,
  isManuallyEdited: fixture.isManuallyEdited,
  externalProvider: fixture.externalProvider,
})

export const fromFixtureDetails = (fixture: AdminFixtureDetailsResponse): FixtureActionState => ({
  status: fixture.status,
  isDeleted: fixture.audit.isDeleted,
  isManuallyEdited: fixture.sync.isManuallyEdited,
  externalProvider: fixture.sync.externalProvider,
})

// Finished and deleted fixtures cannot be changed.
const isClosed = (fixture: FixtureActionState) => fixture.isDeleted || fixture.status === 'Finished'

export const canEditFixture = (fixture: FixtureActionState): boolean => !isClosed(fixture)

export const canCancelFixture = (fixture: FixtureActionState): boolean =>
  !isClosed(fixture) && fixture.status !== 'Cancelled'

// Only provider fixtures locked by a manual edit can return to synchronization; cancelled ones stay locked.
export const canUnlockFixture = (fixture: FixtureActionState): boolean =>
  !isClosed(fixture) &&
  fixture.status !== 'Cancelled' &&
  fixture.isManuallyEdited &&
  fixture.externalProvider !== null

export const canDeleteFixture = (fixture: FixtureActionState): boolean => !fixture.isDeleted

export const canRunFixtureAction = (action: FixtureDialogKind, fixture: FixtureActionState): boolean => {
  switch (action) {
    case 'edit':
      return canEditFixture(fixture)
    case 'cancel':
      return canCancelFixture(fixture)
    case 'unlock':
      return canUnlockFixture(fixture)
    case 'delete':
      return canDeleteFixture(fixture)
  }
}
