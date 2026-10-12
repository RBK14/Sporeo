import { useTranslation } from 'react-i18next'
import { createLink } from '@tanstack/react-router'
import { Alert, Box, Button } from '@mui/material'

import { DescriptionPlaceholderCard } from '@/shared/components/details/DescriptionPlaceholderCard'
import { GalleryPlaceholderCard } from '@/shared/components/details/GalleryPlaceholderCard'
import { ErrorState } from '@/shared/components/ErrorState'
import { FeedbackSnackbar } from '@/shared/components/FeedbackSnackbar'
import { LoadingState } from '@/shared/components/LoadingState'
import { usePageTitle } from '@/shared/layout/usePageTitle'
import { formatDateTime } from '@/shared/utils/formatters'

import { VenueDialogs } from '../components/VenueDialogs'
import { VenueHero } from '../components/details/VenueHero'
import { VenueInfoCard } from '../components/details/VenueInfoCard'
import { VenueLocationCard } from '../components/details/VenueLocationCard'
import { canEditVenue } from '../model/venueActions'
import { useVenueDetailsViewModel } from '../model/useVenueDetailsViewModel'

const ButtonLink = createLink(Button)

// The TopBar shows "Venues › <venue name>" – no subtitle on this page.
export const VenueDetailsPage = () => {
  const { t } = useTranslation()
  const vm = useVenueDetailsViewModel()
  usePageTitle(vm.venue?.name)

  const backButton = (
    <ButtonLink to="/venues" color="inherit" size="small">
      {t('venues.details.backToList')}
    </ButtonLink>
  )
  const retryButton = (
    <Button color="inherit" size="small" onClick={vm.retry} disabled={vm.isFetching}>
      {t('venues.retry')}
    </Button>
  )

  const { venue, venueTarget } = vm

  return (
    <Box>
      {vm.isLoading && <LoadingState label={t('common.states.loading')} />}

      {vm.isNotFound && (
        <ErrorState
          title={t('venues.details.notFound.title')}
          message={t('venues.details.notFound.message')}
          action={backButton}
        />
      )}

      {vm.isLoadError && !vm.isNotFound && (
        <ErrorState
          title={t('common.states.errorTitle')}
          message={t('common.states.errorMessage')}
          action={
            <>
              {backButton}
              {retryButton}
            </>
          }
        />
      )}

      {venue && venueTarget && (
        <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2 }}>
          {vm.isStale && (
            <Alert severity="warning" sx={{ borderRadius: 2 }} action={retryButton}>
              {t('venues.details.staleData')}
            </Alert>
          )}

          <VenueHero
            venue={venue}
            target={venueTarget}
            onAction={(kind) => vm.dialogs.openDialog({ kind, venue: venueTarget })}
          />

          {venue.audit.isDeleted && (
            <Alert severity="error" variant="outlined" sx={{ borderRadius: 2 }}>
              {t('venues.details.deletedBanner', {
                date: venue.audit.deletedOn ? formatDateTime(venue.audit.deletedOn) : '—',
              })}
            </Alert>
          )}

          {/* Content on the left, facts on the right; one column on narrow screens (facts below the content). */}
          <Box
            sx={{
              display: 'grid',
              gridTemplateColumns: { xs: 'minmax(0, 1fr)', md: 'minmax(0, 2fr) minmax(300px, 1fr)' },
              alignItems: 'start',
              gap: 2,
            }}
          >
            <Box sx={{ display: 'flex', flexDirection: 'column', gap: 2, minWidth: 0 }}>
              <VenueLocationCard
                venue={venue}
                onSetLocation={
                  canEditVenue(venueTarget)
                    ? () => vm.dialogs.openDialog({ kind: 'location', venue: venueTarget })
                    : undefined
                }
              />
              <DescriptionPlaceholderCard emptyMessage={t('venues.details.description.empty')} />
              <GalleryPlaceholderCard emptyMessage={t('venues.details.gallery.empty')} />
            </Box>
            <VenueInfoCard venue={venue} />
          </Box>
        </Box>
      )}

      <VenueDialogs dialogs={vm.dialogs} />
      <FeedbackSnackbar feedback={vm.feedback} />
    </Box>
  )
}
