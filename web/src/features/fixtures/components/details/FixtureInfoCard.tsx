import { type ReactNode } from 'react'
import { useTranslation } from 'react-i18next'
import { createLink, type LinkComponentProps } from '@tanstack/react-router'
import { Box, Divider, IconButton, Link, Tooltip, Typography } from '@mui/material'
import EventNoteOutlinedIcon from '@mui/icons-material/EventNoteOutlined'

import { GeocodingStatusChip } from '@/shared/components/GeocodingStatusChip'
import { SectionCard } from '@/shared/components/SectionCard'
import { StatusChip } from '@/shared/components/StatusChip'
import { SyncStateChip } from '@/shared/components/SyncStateChip'
import { formatDateTime } from '@/shared/utils/formatters'

import { type FixturesFilters } from '../../model/fixturesSearch'
import { type FixtureDetails } from '../../model/mapFixtureDetails'
import { ProviderChip } from '../ProviderChip'
import { DetailField } from './DetailField'

const InfoSection = ({ title, children }: { title: string; children: ReactNode }) => (
  <Box component="section">
    <Typography
      variant="caption"
      component="h3"
      sx={{ fontWeight: 'fontWeightBold', color: 'text.secondary', textTransform: 'uppercase', letterSpacing: '0.05em' }}
    >
      {title}
    </Typography>
    <Box component="dl" sx={{ m: 0, mt: 0.5 }}>
      {children}
    </Box>
  </Box>
)

const RouterLink = createLink(Link)
const IconButtonLink = createLink(IconButton)

interface RelatedValueProps {
  name: string
  // Neutral tags after the name, e.g. "2025/26 [current]"; false entries are skipped.
  tags?: (string | false)[]
  // The details page of the related record.
  link: LinkComponentProps<typeof Link>
  // Fixtures list filtered to the related record, with its label.
  fixtures: { search: FixturesFilters; label: string }
}

// A related record (sport, league, season, venue): its name links to its details page, the icon to its fixtures.
const RelatedValue = ({ name, tags = [], link, fixtures }: RelatedValueProps) => (
  <Box component="span" sx={{ display: 'inline-flex', flexWrap: 'wrap', alignItems: 'center', columnGap: 0.75 }}>
    <RouterLink {...link} underline="hover" sx={{ fontWeight: 'fontWeightMedium' }}>
      {name}
    </RouterLink>
    {tags.map((tag) => tag && <StatusChip key={tag} label={tag} />)}
    <Tooltip title={fixtures.label}>
      <IconButtonLink
        to="/fixtures"
        search={fixtures.search}
        size="small"
        aria-label={fixtures.label}
        sx={{ p: 0.25, color: 'text.disabled', '&:hover': { color: 'primary.main' } }}
      >
        <EventNoteOutlinedIcon sx={{ fontSize: 18 }} />
      </IconButtonLink>
    </Tooltip>
  </Box>
)

interface FixtureInfoCardProps {
  fixture: FixtureDetails
}

// Everything the API knows about the fixture besides its headline facts, grouped into one card.
export const FixtureInfoCard = ({ fixture }: FixtureInfoCardProps) => {
  const { t } = useTranslation()
  const deleted = t('fixtures.details.info.deleted')
  const { sport, league, season, venue, sync, audit } = fixture

  return (
    <SectionCard title={t('fixtures.details.info.title')}>
      <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
        <InfoSection title={t('fixtures.details.info.competition')}>
          <DetailField label={t('fixtures.details.info.sport')}>
            <RelatedValue
              name={sport.name}
              tags={[sport.isDeleted && deleted]}
              link={{ to: '/sports/$sportId', params: { sportId: sport.id } }}
              fixtures={{ search: { sportId: sport.id }, label: t('fixtures.details.info.fixturesOf.sport') }}
            />
          </DetailField>
          {/* Each filter keeps its parents, so the fixtures filter bar can offer the matching leagues and seasons. */}
          <DetailField label={t('fixtures.details.info.league')}>
            {league && (
              <RelatedValue
                name={league.name}
                tags={[league.isMonitored && t('fixtures.details.info.monitored'), league.isDeleted && deleted]}
                link={{ to: '/leagues/$leagueId', params: { leagueId: league.id } }}
                fixtures={{
                  search: { sportId: sport.id, leagueId: league.id },
                  label: t('fixtures.details.info.fixturesOf.league'),
                }}
              />
            )}
          </DetailField>
          <DetailField label={t('fixtures.details.info.season')}>
            {season && (
              <RelatedValue
                name={season.name}
                tags={[season.isCurrent && t('fixtures.details.info.current'), season.isDeleted && deleted]}
                link={{ to: '/seasons/$seasonId', params: { seasonId: season.id } }}
                fixtures={{
                  search: { sportId: sport.id, leagueId: league?.id, seasonId: season.id },
                  label: t('fixtures.details.info.fixturesOf.season'),
                }}
              />
            )}
          </DetailField>
        </InfoSection>

        <Divider />

        <InfoSection title={t('fixtures.details.info.venue')}>
          {venue ? (
            <>
              <DetailField label={t('fixtures.details.info.venueName')}>
                <RelatedValue
                  name={venue.name}
                  tags={[venue.isDeleted && deleted]}
                  link={{ to: '/venues/$venueId', params: { venueId: venue.id } }}
                  fixtures={{ search: { venueId: venue.id }, label: t('fixtures.details.info.fixturesOf.venue') }}
                />
              </DetailField>
              <DetailField label={t('fixtures.details.info.address')}>{fixture.venueAddress}</DetailField>
              <DetailField label={t('fixtures.details.info.coordinates')}>
                {fixture.venueCoordinates &&
                  `${fixture.venueCoordinates.latitude.toFixed(5)}, ${fixture.venueCoordinates.longitude.toFixed(5)}`}
              </DetailField>
              <DetailField label={t('fixtures.details.info.geocoding')}>
                <GeocodingStatusChip status={venue.geocodingStatus} />
              </DetailField>
            </>
          ) : (
            <Typography variant="body2" sx={{ color: 'text.disabled', py: 0.75 }}>
              {t('fixtures.details.info.noVenue')}
            </Typography>
          )}
        </InfoSection>

        <Divider />

        <InfoSection title={t('fixtures.details.info.sync')}>
          <DetailField label={t('fixtures.details.info.syncState')}>
            <SyncStateChip syncState={sync.state} />
          </DetailField>
          <DetailField label={t('fixtures.details.info.provider')}>
            <ProviderChip provider={sync.externalProvider} />
          </DetailField>
          {sync.externalProvider && (
            <DetailField label={t('fixtures.details.info.providerId')}>{sync.externalProvider.id}</DetailField>
          )}
          <DetailField label={t('fixtures.details.info.manualEdit')}>
            {sync.isManuallyEdited ? t('fixtures.details.info.manualEditYes') : t('fixtures.details.info.manualEditNo')}
          </DetailField>
        </InfoSection>

        <Divider />

        <InfoSection title={t('fixtures.details.info.record')}>
          <DetailField label={t('fixtures.details.info.createdOn')}>{formatDateTime(audit.createdOn)}</DetailField>
          <DetailField label={t('fixtures.details.info.modifiedOn')}>
            {audit.modifiedOn && formatDateTime(audit.modifiedOn)}
          </DetailField>
          {audit.isDeleted && (
            <DetailField label={t('fixtures.details.info.deletedOn')}>
              {audit.deletedOn && formatDateTime(audit.deletedOn)}
            </DetailField>
          )}
        </InfoSection>
      </Box>
    </SectionCard>
  )
}
