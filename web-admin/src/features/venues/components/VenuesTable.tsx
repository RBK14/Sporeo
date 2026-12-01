// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useTranslation } from 'react-i18next'
import { createLink } from '@tanstack/react-router'
import { Box, Link, Typography } from '@mui/material'

import { DataTable, type DataTableColumn } from '@/shared/components/DataTable'
import { DeletedChip } from '@/shared/components/DeletedChip'
import { GeocodingStatusChip } from '@/shared/components/GeocodingStatusChip'
import { ProviderChip } from '@/shared/components/ProviderChip'
import { RowActions } from '@/shared/components/RowActions'
import { SyncStateChip } from '@/shared/components/SyncStateChip'
import { truncateSx } from '@/shared/styles/truncate'
import { formatCoordinates } from '@/shared/utils/coordinates'

import { formatVenuePlace, fromVenueListItem } from '../model/mapVenues'
import { canRunVenueAction } from '../model/venueActions'
import { type Venue, type VenueDialog } from '../model/venues.types'
import { venueActionAppearance, venueActionKinds } from './venueActionIcons'

// Below this width the table scrolls inside its card instead of squeezing the columns.
const TABLE_MIN_WIDTH = 1120

const RouterLink = createLink(Link)

interface VenuesTableProps {
  venues: Venue[]
  onOpenDialog: (dialog: VenueDialog) => void
}

export const VenuesTable = ({ venues, onOpenDialog }: VenuesTableProps) => {
  const { t } = useTranslation()

  // The venue column takes the remaining width.
  const columns: DataTableColumn<Venue>[] = [
    {
      key: 'venue',
      label: t('venues.columns.venue'),
      render: (venue) => (
        <Box sx={{ display: 'flex', alignItems: 'center', gap: 1, minWidth: 0 }}>
          <RouterLink
            to="/venues/$venueId"
            params={{ venueId: venue.id }}
            variant="subtitle2"
            color="textPrimary"
            underline="hover"
            title={venue.name}
            sx={{ ...truncateSx, minWidth: 0 }}
          >
            {venue.name}
          </RouterLink>
          {venue.audit.isDeleted && <DeletedChip label={t('venues.deleted')} deletedOn={venue.audit.deletedOn} />}
        </Box>
      ),
    },
    {
      key: 'place',
      label: t('venues.columns.place'),
      width: 190,
      cellSx: truncateSx,
      render: (venue) => {
        const place = formatVenuePlace(venue.city, venue.country)

        return (
          <Box component="span" title={place ?? undefined} sx={{ color: place ? 'text.secondary' : 'text.disabled' }}>
            {place ?? '—'}
          </Box>
        )
      },
    },
    {
      key: 'coordinates',
      label: t('venues.columns.coordinates'),
      width: 170,
      render: (venue) =>
        venue.coordinates ? (
          <Typography variant="body2" component="span" sx={{ fontFamily: 'monospace', fontSize: '0.8rem' }}>
            {formatCoordinates(venue.coordinates, 4)}
          </Typography>
        ) : (
          <Typography variant="body2" component="span" sx={{ color: 'error.main' }}>
            {t('venues.noCoordinates')}
          </Typography>
        ),
    },
    {
      key: 'geocoding',
      label: t('venues.columns.geocoding'),
      width: 140,
      render: (venue) => <GeocodingStatusChip status={venue.geocodingStatus} />,
    },
    {
      key: 'fixtures',
      label: t('venues.columns.fixtures'),
      width: 90,
      render: (venue) => venue.fixturesCount,
    },
    {
      key: 'sync',
      label: t('venues.columns.sync'),
      width: 170,
      render: (venue) => <SyncStateChip syncState={venue.syncState} />,
    },
    {
      key: 'provider',
      label: t('venues.columns.provider'),
      width: 130,
      render: (venue) => <ProviderChip provider={venue.externalProvider} />,
    },
    {
      key: 'actions',
      label: t('venues.columns.actions'),
      hideLabel: true,
      width: 204,
      cellSx: { whiteSpace: 'nowrap' },
      render: (venue) => {
        const target = fromVenueListItem(venue)

        return (
          <RowActions
            actions={venueActionKinds.map((kind) => ({
              key: kind,
              ...venueActionAppearance[kind],
              label: t(`venues.actions.${kind}`, { name: venue.name }),
              hint: t(`venues.actions.${kind}Hint`),
              isAvailable: canRunVenueAction(kind, target),
              onClick: () => onOpenDialog({ kind, venue: target }),
            }))}
          />
        )
      },
    },
  ]

  return (
    <DataTable
      rows={venues}
      columns={columns}
      getRowKey={(venue) => venue.id}
      isRowMuted={(venue) => venue.audit.isDeleted}
      minWidth={TABLE_MIN_WIDTH}
    />
  )
}
