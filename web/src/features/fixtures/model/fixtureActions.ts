import { type Fixture, type FixtureCommand } from './fixtures.types'

// Availability of the admin actions as documented by the Fixtures API. The API stays the authority – a fixture
// changed meanwhile is rejected with 409 and handled as a conflict.

// Finished and deleted fixtures cannot be changed.
const isClosed = (fixture: Fixture) => fixture.audit.isDeleted || fixture.status === 'Finished'

export const canEditFixture = (fixture: Fixture): boolean => !isClosed(fixture)

export const canCancelFixture = (fixture: Fixture): boolean => !isClosed(fixture) && fixture.status !== 'Cancelled'

// Only provider fixtures locked by a manual edit can return to synchronization; cancelled ones stay locked.
export const canUnlockFixture = (fixture: Fixture): boolean =>
  !isClosed(fixture) &&
  fixture.status !== 'Cancelled' &&
  fixture.isManuallyEdited &&
  fixture.externalProvider !== null

export const canDeleteFixture = (fixture: Fixture): boolean => !fixture.audit.isDeleted

export const canRunFixtureCommand = (command: FixtureCommand, fixture: Fixture): boolean => {
  switch (command) {
    case 'cancel':
      return canCancelFixture(fixture)
    case 'unlock':
      return canUnlockFixture(fixture)
    case 'delete':
      return canDeleteFixture(fixture)
  }
}
