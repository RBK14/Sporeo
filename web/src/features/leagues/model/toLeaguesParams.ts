import { type GetAdminLeaguesParams } from '../api/generated/models'
import { type LeaguesSearch } from './leaguesSearch'

// Filters left undefined are not sent (axios skips undefined params).
export const toLeaguesParams = (search: LeaguesSearch): GetAdminLeaguesParams => ({
  PageNumber: search.page,
  PageSize: search.pageSize,
  SearchTerm: search.search,
  SportId: search.sportId,
  IsMonitored: search.monitored,
  IsManuallyEdited: search.manual,
  ExternalProviderName: search.provider,
  IncludeDeleted: search.deleted,
})
