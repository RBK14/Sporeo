// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useTranslation } from 'react-i18next'
import { createLink } from '@tanstack/react-router'
import { Box, Divider, IconButton, Tooltip } from '@mui/material'
import EventNoteOutlinedIcon from '@mui/icons-material/EventNoteOutlined'

import { DetailField } from '@/shared/components/details/DetailField'
import { InfoSection } from '@/shared/components/details/InfoSection'
import { ProviderChip } from '@/shared/components/ProviderChip'
import { SectionCard } from '@/shared/components/SectionCard'
import { SyncStateChip } from '@/shared/components/SyncStateChip'
import { formatDateTime } from '@/shared/utils/formatters'

import { type VenueDetails } from '../../model/venues.types'

const IconButtonLink = createLink(IconButton)

interface VenueInfoCardProps {
  venue: VenueDetails
}

// Everything the API knows about the venue besides its location, grouped into one card.
export const VenueInfoCard = ({ venue }: VenueInfoCardProps) => {
  const { t } = useTranslation()
  const { externalProvider, audit } = venue
  const fixturesLabel = t('venues.details.info.fixturesLink')
  const yesNo = (value: boolean) => (value ? t('common.yes') : t('common.no'))

  return (
    <SectionCard
      title={t('venues.details.info.title')}
      action={
        <Tooltip title={fixturesLabel}>
          <IconButtonLink
            to="/fixtures"
            search={{ venueId: venue.id }}
            size="small"
            aria-label={fixturesLabel}
            sx={{ color: 'text.disabled', '&:hover': { color: 'primary.main' } }}
          >
            <EventNoteOutlinedIcon sx={{ fontSize: 20 }} />
          </IconButtonLink>
        </Tooltip>
      }
    >
      <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
        <InfoSection title={t('venues.details.info.fixtures')}>
          <DetailField label={t('venues.details.info.fixturesCount')}>{venue.fixturesCount}</DetailField>
          <DetailField label={t('venues.details.info.nextFixture')}>
            {venue.nextFixtureStartDate && formatDateTime(venue.nextFixtureStartDate)}
          </DetailField>
        </InfoSection>

        <Divider />

        <InfoSection title={t('venues.details.info.sync')}>
          <DetailField label={t('venues.details.info.provider')}>
            <ProviderChip provider={externalProvider} />
          </DetailField>
          {externalProvider && (
            <DetailField label={t('venues.details.info.providerId')}>{externalProvider.id}</DetailField>
          )}
          <DetailField label={t('venues.details.info.syncState')}>
            <SyncStateChip syncState={venue.syncState} />
          </DetailField>
          <DetailField label={t('venues.details.info.manuallyEdited')}>{yesNo(venue.isManuallyEdited)}</DetailField>
        </InfoSection>

        <Divider />

        <InfoSection title={t('venues.details.info.record')}>
          <DetailField label={t('venues.details.info.createdOn')}>{formatDateTime(audit.createdOn)}</DetailField>
          <DetailField label={t('venues.details.info.modifiedOn')}>
            {audit.modifiedOn && formatDateTime(audit.modifiedOn)}
          </DetailField>
          {audit.isDeleted && (
            <DetailField label={t('venues.details.info.deletedOn')}>
              {audit.deletedOn && formatDateTime(audit.deletedOn)}
            </DetailField>
          )}
        </InfoSection>
      </Box>
    </SectionCard>
  )
}
