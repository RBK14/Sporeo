// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useTranslation } from 'react-i18next'
import { Box, Button, Divider, Link } from '@mui/material'
import EditLocationAltOutlinedIcon from '@mui/icons-material/EditLocationAltOutlined'
import OpenInNewIcon from '@mui/icons-material/OpenInNew'

import { DetailField } from '@/shared/components/details/DetailField'
import { InfoSection } from '@/shared/components/details/InfoSection'
import { GeocodingStatusChip } from '@/shared/components/GeocodingStatusChip'
import { SectionCard } from '@/shared/components/SectionCard'
import { type Coordinates, formatCoordinates } from '@/shared/utils/coordinates'
import { formatDateTime } from '@/shared/utils/formatters'

import { type VenueDetails } from '../../model/venues.types'

// The app has no map component – the location opens on OpenStreetMap instead.
const toOpenStreetMapUrl = ({ latitude, longitude }: Coordinates) =>
  `https://www.openstreetmap.org/?mlat=${latitude}&mlon=${longitude}#map=17/${latitude}/${longitude}`

interface VenueLocationCardProps {
  venue: VenueDetails
  // Undefined when the location cannot be changed (a deleted venue).
  onSetLocation?: () => void
}

// Address, coordinates and the outcome of geocoding – what an administrator verifies on a venue.
export const VenueLocationCard = ({ venue, onSetLocation }: VenueLocationCardProps) => {
  const { t } = useTranslation()
  const { address, coordinates, geocoding } = venue

  return (
    <SectionCard
      title={t('venues.details.location.title')}
      subtitle={t('venues.details.location.subtitle')}
      action={
        onSetLocation && (
          <Button size="small" startIcon={<EditLocationAltOutlinedIcon />} onClick={onSetLocation}>
            {t('venues.actions.locationHint')}
          </Button>
        )
      }
    >
      <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
        <InfoSection title={t('venues.details.location.address')}>
          <DetailField label={t('venues.form.street')}>{address?.street}</DetailField>
          <DetailField label={t('venues.form.city')}>{address?.city}</DetailField>
          <DetailField label={t('venues.form.country')}>{address?.country}</DetailField>
        </InfoSection>

        <Divider />

        <InfoSection title={t('venues.details.location.coordinates')}>
          <DetailField label={t('venues.details.location.position')}>
            {coordinates && (
              <Box component="span" sx={{ display: 'inline-flex', alignItems: 'center', gap: 1, flexWrap: 'wrap' }}>
                <Box component="span" sx={{ fontFamily: 'monospace' }}>
                  {formatCoordinates(coordinates)}
                </Box>
                <Link
                  href={toOpenStreetMapUrl(coordinates)}
                  target="_blank"
                  rel="noopener noreferrer"
                  underline="hover"
                  sx={{ display: 'inline-flex', alignItems: 'center', gap: 0.5 }}
                >
                  {t('venues.details.location.openMap')}
                  <OpenInNewIcon sx={{ fontSize: 14 }} />
                </Link>
              </Box>
            )}
          </DetailField>
        </InfoSection>

        <Divider />

        <InfoSection title={t('venues.details.location.geocoding')}>
          <DetailField label={t('venues.details.location.status')}>
            <GeocodingStatusChip status={geocoding.status} />
          </DetailField>
          <DetailField label={t('venues.details.location.lastAttempt')}>
            {geocoding.lastAttemptOn && formatDateTime(geocoding.lastAttemptOn)}
          </DetailField>
          {geocoding.errorCode && (
            <DetailField label={t('venues.details.location.error')}>
              <Box component="span" sx={{ color: 'error.main' }}>
                {geocoding.errorCode}
              </Box>
            </DetailField>
          )}
        </InfoSection>
      </Box>
    </SectionCard>
  )
}
