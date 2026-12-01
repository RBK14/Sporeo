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
import { formatDateTime } from '@/shared/utils/formatters'

import { type Sport } from '../../model/sports.types'

const IconButtonLink = createLink(IconButton)

interface SportInfoCardProps {
  sport: Sport
}

// Everything the API knows about the sport besides its headline facts, grouped into one card.
export const SportInfoCard = ({ sport }: SportInfoCardProps) => {
  const { t } = useTranslation()
  const { externalProvider, audit } = sport
  const fixturesLabel = t('sports.details.info.fixtures')

  return (
    <SectionCard
      title={t('sports.details.info.title')}
      action={
        <Tooltip title={fixturesLabel}>
          <IconButtonLink
            to="/fixtures"
            // Deleting a sport deletes its fixtures – the link then shows them among the deleted ones.
            search={{ sportId: sport.id, deleted: audit.isDeleted || undefined }}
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
        <InfoSection title={t('sports.details.info.leagues')}>
          <DetailField label={t('sports.details.info.leaguesCount')}>{sport.leaguesCount}</DetailField>
          <DetailField label={t('sports.details.info.monitoredCount')}>{sport.monitoredLeaguesCount}</DetailField>
          <DetailField label={t('sports.details.info.active')}>
            {sport.monitoredLeaguesCount > 0 ? t('sports.details.info.activeYes') : t('sports.details.info.activeNo')}
          </DetailField>
        </InfoSection>

        <Divider />

        <InfoSection title={t('sports.details.info.sync')}>
          <DetailField label={t('sports.details.info.provider')}>
            <ProviderChip provider={externalProvider} />
          </DetailField>
          {externalProvider && (
            <DetailField label={t('sports.details.info.providerId')}>{externalProvider.id}</DetailField>
          )}
        </InfoSection>

        <Divider />

        <InfoSection title={t('sports.details.info.record')}>
          <DetailField label={t('sports.details.info.createdOn')}>{formatDateTime(audit.createdOn)}</DetailField>
          <DetailField label={t('sports.details.info.modifiedOn')}>
            {audit.modifiedOn && formatDateTime(audit.modifiedOn)}
          </DetailField>
          {audit.isDeleted && (
            <DetailField label={t('sports.details.info.deletedOn')}>
              {audit.deletedOn && formatDateTime(audit.deletedOn)}
            </DetailField>
          )}
        </InfoSection>
      </Box>
    </SectionCard>
  )
}
