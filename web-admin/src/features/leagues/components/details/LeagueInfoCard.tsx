// Sporeo - engineering thesis project
// Copyright (c) 2026 Maciej Rybka
// SPDX-License-Identifier: MIT

import { useTranslation } from 'react-i18next'
import { createLink } from '@tanstack/react-router'
import { Box, Divider, IconButton, Link, Tooltip } from '@mui/material'
import EventNoteOutlinedIcon from '@mui/icons-material/EventNoteOutlined'

import { DeletedChip } from '@/shared/components/DeletedChip'
import { DetailField } from '@/shared/components/details/DetailField'
import { InfoSection } from '@/shared/components/details/InfoSection'
import { ProviderChip } from '@/shared/components/ProviderChip'
import { SectionCard } from '@/shared/components/SectionCard'
import { SyncStateChip } from '@/shared/components/SyncStateChip'
import { formatDateTime } from '@/shared/utils/formatters'

import { type LeagueDetails } from '../../model/leagues.types'

const RouterLink = createLink(Link)
const IconButtonLink = createLink(IconButton)

interface LeagueInfoCardProps {
  league: LeagueDetails
}

// Everything the API knows about the league besides its headline facts, grouped into one card.
export const LeagueInfoCard = ({ league }: LeagueInfoCardProps) => {
  const { t } = useTranslation()
  const { sport, externalProvider, audit } = league
  const currentSeason = league.seasons.find((season) => season.isCurrent && !season.audit.isDeleted)
  const fixturesLabel = t('leagues.details.info.fixtures')
  const yesNo = (value: boolean) => (value ? t('common.yes') : t('common.no'))

  return (
    <SectionCard
      title={t('leagues.details.info.title')}
      action={
        <Tooltip title={fixturesLabel}>
          <IconButtonLink
            to="/fixtures"
            // The sport is kept, so the fixtures filter bar can offer the league. Deleting a league deletes its
            // fixtures – the link then shows them among the deleted ones.
            search={{ sportId: sport.id, leagueId: league.id, deleted: audit.isDeleted || undefined }}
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
        <InfoSection title={t('leagues.details.info.league')}>
          <DetailField label={t('leagues.details.info.sport')}>
            <Box component="span" sx={{ display: 'inline-flex', alignItems: 'center', gap: 0.75 }}>
              <RouterLink to="/sports/$sportId" params={{ sportId: sport.id }} underline="hover">
                {sport.name}
              </RouterLink>
              {sport.isDeleted && <DeletedChip label={t('leagues.deleted')} deletedOn={null} />}
            </Box>
          </DetailField>
          <DetailField label={t('leagues.details.info.country')}>{league.country}</DetailField>
          <DetailField label={t('leagues.details.info.currentSeason')}>
            {currentSeason?.name}
          </DetailField>
        </InfoSection>

        <Divider />

        <InfoSection title={t('leagues.details.info.sync')}>
          <DetailField label={t('leagues.details.info.provider')}>
            <ProviderChip provider={externalProvider} />
          </DetailField>
          {externalProvider && (
            <DetailField label={t('leagues.details.info.providerId')}>{externalProvider.id}</DetailField>
          )}
          <DetailField label={t('leagues.details.info.syncState')}>
            <SyncStateChip syncState={league.syncState} />
          </DetailField>
          <DetailField label={t('leagues.details.info.monitored')}>{yesNo(league.isMonitored)}</DetailField>
          <DetailField label={t('leagues.details.info.manuallyEdited')}>{yesNo(league.isManuallyEdited)}</DetailField>
        </InfoSection>

        <Divider />

        <InfoSection title={t('leagues.details.info.record')}>
          <DetailField label={t('leagues.details.info.createdOn')}>{formatDateTime(audit.createdOn)}</DetailField>
          <DetailField label={t('leagues.details.info.modifiedOn')}>
            {audit.modifiedOn && formatDateTime(audit.modifiedOn)}
          </DetailField>
          {audit.isDeleted && (
            <DetailField label={t('leagues.details.info.deletedOn')}>
              {audit.deletedOn && formatDateTime(audit.deletedOn)}
            </DetailField>
          )}
        </InfoSection>
      </Box>
    </SectionCard>
  )
}
