import { toCount } from '@/shared/utils/toCount'

import { type PagedResponseOfCatalogSportResponse } from '../api/generated/models'
import { type CatalogPageData } from './catalog.types'

export const mapCatalog = (response: PagedResponseOfCatalogSportResponse): CatalogPageData => ({
  sports: response.items,
  totalCount: toCount(response.totalCount),
})
