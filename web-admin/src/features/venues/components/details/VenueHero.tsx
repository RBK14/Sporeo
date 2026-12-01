// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { type ReactElement, type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { Box, Button, Paper, Typography } from '@mui/material'
import CloudSyncOutlinedIcon from '@mui/icons-material/CloudSyncOutlined'
import EventNoteOutlinedIcon from '@mui/icons-material/EventNoteOutlined'
import MyLocationOutlinedIcon from '@mui/icons-material/MyLocationOutlined'
import PlaceOutlinedIcon from '@mui/icons-material/PlaceOutlined'
import StadiumOutlinedIcon from '@mui/icons-material/StadiumOutlined'

import { DeletedChip } from '@/shared/components/DeletedChip'
import { DetailsCover } from '@/shared/components/details/DetailsCover'
import { GeocodingStatusChip } from '@/shared/components/GeocodingStatusChip'
import { SyncStateChip } from '@/shared/components/SyncStateChip'
import { formatCoordinates } from '@/shared/utils/coordinates'

import { formatVenuePlace } from '../../model/mapVenues'
import { canRunVenueAction } from '../../model/venueActions'
import { type VenueDetails, type VenueDialogKind, type VenueDialogTarget } from '../../model/venues.types'
import { venueActionAppearance, venueActionKinds } from '../venueActionIcons'

const MetaItem = ({ icon, children }: { icon: ReactElement; children: ReactNode }) => (
  <Box
    component="li"
    sx={{ display: 'flex', alignItems: 'center', gap: 0.75, minWidth: 0, '& svg': { fontSize: 18, color: 'text.disabled' } }}
  >
    {icon}
    <Typography variant="body2" noWrap sx={{ color: 'text.secondary' }}>
      {children}
    </Typography>
  </Box>
)

interface VenueHeroProps {
  venue: VenueDetails
  // The venue as the action rules see it.
  target: VenueDialogTarget
  onAction: (kind: VenueDialogKind) => void
}

// Top of the details page: cover photo (placeholder until the API stores photos), states, key facts and the actions
// available for the venue. The venue name is not repeated here – it is the page title in the TopBar.
export const VenueHero = ({ venue, target, onAction }: VenueHeroProps) => {
  const { t } = useTranslation()
  const availableActions = venueActionKinds.filter((kind) => canRunVenueAction(kind, target))

  return (
    <Paper variant="outlined" component="section" sx={{ borderRadius: 2, overflow: 'hidden' }}>
      <DetailsCover icon={<StadiumOutlinedIcon aria-hidden />} isMuted={venue.audit.isDeleted} />

      <Box
        sx={{
          p: 2.5,
          display: 'flex',
          flexDirection: { xs: 'column', md: 'row' },
          alignItems: { md: 'flex-end' },
          justifyContent: 'space-between',
          gap: 2,
        }}
      >
        <Box sx={{ minWidth: 0, display: 'flex', flexDirection: 'column', gap: 1.5 }}>
          <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 0.75 }}>
            <GeocodingStatusChip status={venue.geocoding.status} />
            <SyncStateChip syncState={venue.syncState} />
            {venue.audit.isDeleted && <DeletedChip label={t('venues.deleted')} deletedOn={venue.audit.deletedOn} />}
          </Box>
          <Box
            component="ul"
            sx={{ listStyle: 'none', m: 0, p: 0, display: 'flex', flexWrap: 'wrap', columnGap: 3, rowGap: 1 }}
          >
            <MetaItem icon={<PlaceOutlinedIcon />}>
              {formatVenuePlace(venue.address?.city, venue.address?.country) ?? t('venues.details.noAddress')}
            </MetaItem>
            <MetaItem icon={<MyLocationOutlinedIcon />}>
              {venue.coordinates ? formatCoordinates(venue.coordinates) : t('venues.details.noCoordinates')}
            </MetaItem>
            <MetaItem icon={<EventNoteOutlinedIcon />}>
              {t('venues.details.fixturesSummary', { count: venue.fixturesCount })}
            </MetaItem>
            <MetaItem icon={<CloudSyncOutlinedIcon />}>
              {venue.externalProvider?.displayName ?? t('common.provider.none')}
            </MetaItem>
          </Box>
        </Box>

        {availableActions.length > 0 && (
          <Box sx={{ display: 'flex', flexWrap: 'wrap', gap: 1, flexShrink: 0 }}>
            {availableActions.map((kind) => {
              const { icon, color } = venueActionAppearance[kind]

              return (
                <Button
                  key={kind}
                  variant="outlined"
                  size="small"
                  color={color ?? 'inherit'}
                  startIcon={icon}
                  onClick={() => onAction(kind)}
                >
                  {t(`venues.actions.${kind}Hint`)}
                </Button>
              )
            })}
          </Box>
        )}
      </Box>
    </Paper>
  )
}
