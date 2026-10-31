import { type GetAdminVenuesParams } from '../api/generated/models'
import { type VenuesSearch } from './venuesSearch'

// Filters left undefined are not sent (axios skips undefined params).
export const toVenuesParams = (search: VenuesSearch): GetAdminVenuesParams => ({
  PageNumber: search.page,
  PageSize: search.pageSize,
  SearchTerm: search.search,
  Country: search.country,
  City: search.city,
  HasCoordinates: search.coordinates,
  GeocodingStatuses: search.geocoding,
  IsManuallyEdited: search.manual,
  IncludeDeleted: search.deleted,
})
