// View types of the fixtures page. Fixtures are used as returned by the API; only the paging count is normalized
// in mapFixtures.
import { type AdminFixtureListItemResponse } from '../api/generated/models'

export type Fixture = AdminFixtureListItemResponse

export interface FixturesPageData {
  fixtures: Fixture[]
  // Number of fixtures matching the filters across all pages.
  totalCount: number
}

// Commands confirmed in a dialog and sent without a body.
export type FixtureCommand = 'cancel' | 'unlock' | 'delete'

// The dialog opened for a fixture row.
export interface FixtureDialog {
  kind: 'edit' | FixtureCommand
  fixture: Fixture
}
