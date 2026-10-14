import { memo } from 'react'
import { List } from 'react-native-paper'

import { formatDateTime } from '@/shared/utils/formatters'

import { type FixtureListItemResponse } from '../api/generated/models'

interface FixtureListItemProps {
  fixture: FixtureListItemResponse
}

export const FixtureListItem = memo(function FixtureListItem({ fixture }: FixtureListItemProps) {
  const details = [fixture.sportName, fixture.leagueName].filter(Boolean).join(' · ')

  return (
    <List.Item
      title={fixture.name}
      description={`${formatDateTime(fixture.startDate)}\n${details}`}
      descriptionNumberOfLines={2}
      left={(props) => <List.Icon {...props} icon="calendar-star" />}
    />
  )
})
